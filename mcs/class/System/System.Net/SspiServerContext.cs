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

using System.ComponentModel;
using System.Security.Authentication.ExtendedProtection;
using System.Net.Security;
using System.Security.Principal;

namespace System.Net
{
	sealed class SspiServerContext
	{
		public static bool IsSupported {
			get { return true; }
		}

		static readonly Lazy<bool> supports_extended_protection = new Lazy<bool> (CheckExtendedProtection);

		public static bool SupportsExtendedProtection {
			get { return supports_extended_protection.Value; }
		}

		// A handshake between two contexts, like .NET Framework before Windows 7. Only
		// the answer that the system does not know the name of the service means no.
		static bool CheckExtendedProtection ()
		{
			NTAuthentication client = null, server = null;
			try {
				client = new NTAuthentication (false, NegotiationInfoClass.NTLM, CredentialCache.DefaultNetworkCredentials,
					"http/localhost", ContextFlagsPal.Connection | ContextFlagsPal.InitIdentify, null);
				server = new NTAuthentication (true, NegotiationInfoClass.NTLM, CredentialCache.DefaultNetworkCredentials,
					null, ContextFlagsPal.Connection, null);

				byte[] blob = null;
				while (!server.IsCompleted) {
					SecurityStatusPal status;
					blob = client.GetOutgoingBlob (blob, false, out status);
					if (blob == null)
						return true;
					blob = server.GetOutgoingBlob (blob, false, out status);
					if (blob == null && !server.IsCompleted)
						return true;
				}
				if (!server.IsValidContext)
					return true;

				SecurityStatusPal contextStatus;
				int error;
				SSPIWrapper.QueryContextAttributes (GlobalSSPI.SSPIAuth, server.GetContext (out contextStatus),
					Interop.SspiCli.ContextAttribute.SECPKG_ATTR_CLIENT_SPECIFIED_TARGET, out error);
				return (Interop.SECURITY_STATUS) error != Interop.SECURITY_STATUS.Unsupported;
			} catch (Win32Exception) {
				return true;
			} finally {
				if (client != null)
					client.CloseContext ();
				if (server != null)
					server.CloseContext ();
			}
		}

		readonly NTAuthentication context;

		public SspiServerContext (AuthenticationSchemes scheme, ExtendedProtectionPolicy policy, ChannelBinding binding)
		{
			Scheme = scheme;
			context = new NTAuthentication (true, GetPackage (scheme), CredentialCache.DefaultNetworkCredentials, null, GetContextFlags (policy), binding);
		}

		public AuthenticationSchemes Scheme { get; private set; }

		public bool IsCompleted {
			get { return context.IsCompleted; }
		}

		public string ProtocolName {
			get { return context.ProtocolName; }
		}

		static ContextFlagsPal GetContextFlags (ExtendedProtectionPolicy policy)
		{
			ContextFlagsPal flags = ContextFlagsPal.Connection;
			if (policy.PolicyEnforcement != PolicyEnforcement.Never) {
				if (policy.PolicyEnforcement == PolicyEnforcement.WhenSupported)
					flags |= ContextFlagsPal.AllowMissingBindings;
				if (policy.ProtectionScenario == ProtectionScenario.TrustedProxy)
					flags |= ContextFlagsPal.ProxyBindings;
			}
			return flags;
		}

		public bool CheckServiceName (ExtendedProtectionPolicy policy, bool secure, ServiceNameStore defaultServiceNames)
		{
			// Kerberos has already checked it.
			if (context.IsKerberos || policy.PolicyEnforcement == PolicyEnforcement.Never)
				return true;
			// The channel binding is checked instead.
			if (secure && policy.ProtectionScenario == ProtectionScenario.TransportSelected)
				return true;

			string name = context.ClientSpecifiedSpn;
			if (string.IsNullOrEmpty (name))
				return policy.PolicyEnforcement == PolicyEnforcement.WhenSupported;
			if (ServiceNameCollection.Match (name, "http/localhost"))
				return true;

			ServiceNameCollection names = policy.CustomServiceNames;
			if (names == null) {
				names = defaultServiceNames.ServiceNames;
				if (names.Count == 0)
					throw new InvalidOperationException (SR.GetString (SR.net_listener_no_spns));
			}
			return names.Contains (name);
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
