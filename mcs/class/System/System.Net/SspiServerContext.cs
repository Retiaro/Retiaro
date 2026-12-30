//
// System.Net.SspiServerContext: server side of a handshake with the Windows security packages
//
// Permission is hereby granted, free of charge, to any person obtaining
// a copy of this software and associated documentation files (the
// "Software"), to deal in the Software without restriction, including
// without limitation the rights to use, copy, modify, merge, publish,
// distribute, sublicense, and/or sell copies of the Software, and to
// permit persons to whom the Software is furnished to do so, subject to
// the following conditions:
// 
// The above copyright notice and this permission notice shall be
// included in all copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
// MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
// NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE
// LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION
// OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION
// WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
//

using System.Net.Security;
using System.Security.Principal;

namespace System.Net
{
	sealed class SspiServerContext
	{
		public static bool IsSupported {
			get { return true; }
		}

		readonly NTAuthentication context;

		public SspiServerContext (AuthenticationSchemes scheme)
		{
			Scheme = scheme;
			context = new NTAuthentication (true, GetPackage (scheme), CredentialCache.DefaultNetworkCredentials, null, ContextFlagsPal.Connection, null);
		}

		public AuthenticationSchemes Scheme { get; private set; }

		public bool IsCompleted {
			get { return context.IsCompleted; }
		}

		public string ProtocolName {
			get { return context.ProtocolName; }
		}

		static string GetPackage (AuthenticationSchemes scheme)
		{
			return scheme == AuthenticationSchemes.Ntlm ? NegotiationInfoClass.NTLM : NegotiationInfoClass.Negotiate;
		}

		// Returns HttpStatusCode.OK, or the status of the answer to send.
		public HttpStatusCode Accept (byte[] incoming, out byte[] outgoing)
		{
			SecurityStatusPal status;
			outgoing = context.GetOutgoingBlob (incoming, false, out status);
			if ((int) status.ErrorCode < (int) SecurityStatusPalErrorCode.OutOfMemory && context.IsValidContext)
				return HttpStatusCode.OK;
			return GetHttpStatus (status.ErrorCode);
		}

		public HttpStatusCode CreatePrincipal (out WindowsPrincipal principal, out string serviceName)
		{
			principal = null;
			serviceName = context.ClientSpecifiedSpn;

			SecurityStatusPal status;
			SafeDeleteContext securityContext = context.GetContext (out status);
			if (status.ErrorCode != SecurityStatusPalErrorCode.OK)
				return GetHttpStatus (status.ErrorCode);

			SecurityContextTokenHandle token = null;
			try {
				var result = (Interop.SECURITY_STATUS) SSPIWrapper.QuerySecurityContextToken (
					GlobalSSPI.SSPIAuth, securityContext, out token);
				if (result != Interop.SECURITY_STATUS.OK)
					return GetHttpStatus (SecurityStatusAdapterPal.GetSecurityStatusPalFromInterop (result).ErrorCode);

				principal = new WindowsPrincipal (new WindowsIdentity (token.DangerousGetHandle (),
					ProtocolName, WindowsAccountType.Normal, true));
				return HttpStatusCode.OK;
			} finally {
				if (token != null)
					token.Dispose ();
			}
		}

		public void Close ()
		{
			context.CloseContext ();
		}

		static HttpStatusCode GetHttpStatus (SecurityStatusPalErrorCode error)
		{
			switch (error) {
			case SecurityStatusPalErrorCode.LogonDenied:
			case SecurityStatusPalErrorCode.UnknownCredentials:
			case SecurityStatusPalErrorCode.NoImpersonation:
			case SecurityStatusPalErrorCode.NoAuthenticatingAuthority:
			case SecurityStatusPalErrorCode.UntrustedRoot:
			case SecurityStatusPalErrorCode.CertExpired:
			case SecurityStatusPalErrorCode.SmartcardLogonRequired:
			case SecurityStatusPalErrorCode.BadBinding:
				return HttpStatusCode.Unauthorized;

			// Without a first message, the packages report an invalid handle.
			case SecurityStatusPalErrorCode.InvalidHandle:
			case SecurityStatusPalErrorCode.InvalidToken:
			case SecurityStatusPalErrorCode.CannotPack:
			case SecurityStatusPalErrorCode.QopNotSupported:
			case SecurityStatusPalErrorCode.NoCredentials:
			case SecurityStatusPalErrorCode.MessageAltered:
			case SecurityStatusPalErrorCode.OutOfSequence:
			case SecurityStatusPalErrorCode.IncompleteMessage:
			case SecurityStatusPalErrorCode.IncompleteCredentials:
			case SecurityStatusPalErrorCode.WrongPrincipal:
			case SecurityStatusPalErrorCode.TimeSkew:
			case SecurityStatusPalErrorCode.IllegalMessage:
			case SecurityStatusPalErrorCode.CertUnknown:
			case SecurityStatusPalErrorCode.AlgorithmMismatch:
			case SecurityStatusPalErrorCode.SecurityQosFailed:
			case SecurityStatusPalErrorCode.UnsupportedPreauth:
				return HttpStatusCode.BadRequest;

			default:
				return HttpStatusCode.InternalServerError;
			}
		}
	}
}
