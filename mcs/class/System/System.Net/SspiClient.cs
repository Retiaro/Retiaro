//
// System.Net.SspiClient: HTTP client authentication with the Windows security packages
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

using System.Runtime.InteropServices;
using System.Net.Security;
using System.Security.Authentication.ExtendedProtection;
using System.Security.Principal;

namespace System.Net
{
	abstract class SspiClient : ISessionAuthenticationModule
	{
		public abstract string AuthenticationType { get; }

		public abstract bool CanPreAuthenticate { get; }

		public Authorization PreAuthenticate (WebRequest webRequest, ICredentials credentials)
		{
			return null;
		}

		public Authorization Authenticate (string challenge, WebRequest webRequest, ICredentials credentials)
		{
			if (credentials == null || challenge == null)
				return null;

			var request = webRequest as HttpWebRequest;
			if (request == null)
				return null;

			string incoming;
			if (!FindToken (challenge, AuthenticationType, out incoming))
				return null;

			var context = request.AuthenticationSession as NTAuthentication;
			if (context == null) {
				// The server cannot start the handshake.
				if (incoming != null)
					return null;

				Uri uri = request.AuthenticationUri;
				NetworkCredential credential = credentials.GetCredential (uri, AuthenticationType);
				if (credential == null)
					return null;
				if (credential != CredentialCache.DefaultNetworkCredentials && string.IsNullOrEmpty (credential.UserName))
					return null;

				ICredentialPolicy policy = AuthenticationManager.CredentialPolicy;
				if (policy != null && !policy.ShouldSendCredential (uri, request, credential, this))
					return null;

				SpnToken target = AuthenticationManager.GetTargetName (uri, () => CreateTargetName (uri, request));
				ContextFlagsPal flags = GetContextFlags (request);
				if (!target.IsTrusted)
					flags |= ContextFlagsPal.UnverifiedTargetName;

				WindowsIdentity caller = credential == CredentialCache.DefaultNetworkCredentials ? request.CallerIdentity : null;
				using (caller?.Impersonate ())
					context = new NTAuthentication (false, AuthenticationType, credential,
						target.Spn, flags, request.AuthenticationBinding);
				request.AuthenticationSession = context;
			} else if (incoming == null) {
				// A challenge without a token after ours: the server refused it.
				ClearSession (request);
				return null;
			}

			string token = context.GetOutgoingBlob (incoming);
			if (token == null) {
				ClearSession (request);
				return null;
			}

			return new Authorization (AuthenticationType + " " + token, context.IsCompleted) {
				// NTLM authenticates the connection, and the first message must go
				// without the body of the request. Kerberos has only one message.
				IsConnectionHandshake = !context.IsKerberos
			};
		}

		public void Update (string[] challenges, HttpWebRequest request, Authorization authorization)
		{
			var context = request.AuthenticationSession as NTAuthentication;
			if (context == null)
				return;

			authorization.MutuallyAuthenticated = false;
			try {
				if (challenges != null && AuthenticationType != NegotiationInfoClass.NTLM) {
					foreach (string challenge in challenges) {
						string incoming;
						if (!FindToken (challenge, AuthenticationType, out incoming) || incoming == null)
							continue;
						if (!context.IsCompleted)
							context.GetOutgoingBlob (incoming);
						authorization.MutuallyAuthenticated = context.IsCompleted && context.IsMutualAuthFlag;
						break;
					}
				}
			} catch (Exception) {
				// The answer is still good, unless the caller asks for
				// AuthenticationLevel.MutualAuthRequired.
			} finally {
				ClearSession (request);
			}
		}

		public void ClearSession (HttpWebRequest request)
		{
			var context = request.AuthenticationSession as NTAuthentication;
			request.AuthenticationSession = null;
			if (context != null)
				context.CloseContext ();
		}

		static SpnToken CreateTargetName (Uri uri, HttpWebRequest request)
		{
			bool address = uri.HostNameType == UriHostNameType.IPv4 || uri.HostNameType == UriHostNameType.IPv6;
			string host = uri.Host;
			if (!request.IsAuthenticatingProxy && (request.ServicePoint.UsesProxy || request.UseCustomHost)) {
				if (address || host.IndexOf ('.') >= 0)
					return new SpnToken ("HTTP/" + host);
			} else if (address) {
				return new SpnToken ("HTTP/" + IPAddress.Parse (host));
			}

			const int AI_CANONNAME = 0x2, AI_FQDN = 0x20000;
			string canonical = ResolveName (host, AI_CANONNAME);
			if (canonical == null)
				return new SpnToken ("HTTP/" + host);
			bool trusted = SameHost (host, canonical);
			if (!trusted) {
				string resolved = ResolveName (host, AI_FQDN);
				trusted = resolved == null || SameHost (canonical, resolved);
			}
			return new SpnToken ("HTTP/" + canonical, trusted);
		}

		static bool SameHost (string a, string b)
		{
			return string.Equals (NormalizeHost (a), NormalizeHost (b), StringComparison.OrdinalIgnoreCase);
		}

		static string NormalizeHost (string host)
		{
			Uri uri;
			return Uri.TryCreate ("http://" + host, UriKind.Absolute, out uri) ? uri.GetComponents (UriComponents.NormalizedHost, UriFormat.SafeUnescaped) : host;
		}

		[StructLayout (LayoutKind.Sequential)]
		struct AddressInfo
		{
			public int Flags, Family, SocketType, Protocol;
			public IntPtr AddressLength, CanonicalName, Address, Next;
		}

		[DllImport ("ws2_32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
		static extern int GetAddrInfoW (string name, string service, ref AddressInfo hints, out IntPtr result);

		[DllImport ("ws2_32.dll", ExactSpelling = true)]
		static extern void FreeAddrInfoW (IntPtr info);

		static string ResolveName (string host, int flags)
		{
			var hints = new AddressInfo { Flags = flags };
			IntPtr info;
			if (GetAddrInfoW (host, null, ref hints, out info) != 0 || info == IntPtr.Zero)
				return null;
			try {
				IntPtr name = Marshal.PtrToStructure<AddressInfo> (info).CanonicalName;
				string text = name == IntPtr.Zero ? null : Marshal.PtrToStringUni (name);
				return string.IsNullOrEmpty (text) ? null : text;
			} finally {
				FreeAddrInfoW (info);
			}
		}

		static ContextFlagsPal GetContextFlags (WebRequest request)
		{
			ContextFlagsPal flags = ContextFlagsPal.Connection;

			switch (request.ImpersonationLevel) {
			case TokenImpersonationLevel.Anonymous:
				throw new NotSupportedException (SR.net_auth_no_anonymous_support);
			case TokenImpersonationLevel.Identification:
				flags |= ContextFlagsPal.InitIdentify;
				break;
			case TokenImpersonationLevel.Delegation:
				flags |= ContextFlagsPal.Delegate;
				break;
			}

			if (request.AuthenticationLevel != AuthenticationLevel.None)
				flags |= ContextFlagsPal.MutualAuth;

			return flags;
		}

		// Looks for "scheme" or "scheme token" in a header, which can hold several
		// challenges separated by commas. Quoted strings are skipped.
		internal static bool FindToken (string header, string scheme, out string token)
		{
			token = null;
			int pos = 0;
			while (pos < header.Length) {
				int end = pos;
				bool quoted = false;
				for (; end < header.Length; end++) {
					char c = header [end];
					if (c == '"')
						quoted = !quoted;
					else if (quoted && c == '\\')
						end++;
					else if (c == ',' && !quoted)
						break;
				}
				end = Math.Min (end, header.Length);

				string challenge = header.Substring (pos, end - pos).Trim ();
				if (challenge.StartsWith (scheme, StringComparison.OrdinalIgnoreCase)) {
					if (challenge.Length == scheme.Length)
						return true;
					if (challenge [scheme.Length] == ' ' || challenge [scheme.Length] == '\t') {
						token = challenge.Substring (scheme.Length).Trim ();
						return true;
					}
				}
				pos = end + 1;
			}
			return false;
		}
	}

	class NegotiateClient : SspiClient
	{
		public override string AuthenticationType {
			get { return NegotiationInfoClass.Negotiate; }
		}

		public override bool CanPreAuthenticate {
			get { return true; }
		}
	}

	class KerberosClient : SspiClient
	{
		public override string AuthenticationType {
			get { return NegotiationInfoClass.Kerberos; }
		}

		public override bool CanPreAuthenticate {
			get { return true; }
		}
	}

	class NtlmClient : SspiClient
	{
		public override string AuthenticationType {
			get { return NegotiationInfoClass.NTLM; }
		}

		public override bool CanPreAuthenticate {
			get { return false; }
		}
	}
}
