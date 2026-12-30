//
// System.Net.HttpListenerAuthentication: checks the Authorization header of a request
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

using System.Security.Authentication.ExtendedProtection;
using System.Collections.Generic;
using System.Security.Principal;
using System.Text;

namespace System.Net
{
	static class HttpListenerAuthentication
	{
		const AuthenticationSchemes WindowsSchemes = AuthenticationSchemes.Negotiate | AuthenticationSchemes.Ntlm;

		// Returns false when the request was answered here and must not reach the
		// application.
		public static bool Authenticate (HttpListenerContext context)
		{
			HttpListener listener = context.Listener;
			HttpConnection connection = context.Connection;
			string header = context.Request.Headers ["Authorization"];

			if (listener.UnsafeConnectionNtlmAuthentication) {
				if (header == null && connection.AuthenticatedPrincipal != null) {
					context.SetIdentity (connection.AuthenticatedPrincipal);
					return true;
				}
			}
			connection.AuthenticatedPrincipal = null;

			AuthenticationSchemes schemes;
			ExtendedProtectionPolicy policy;
			try {
				schemes = listener.SelectAuthenticationScheme (context);
			} catch (Exception) {
				return Refuse (context, HttpStatusCode.InternalServerError);
			}

			try {
				policy = listener.SelectExtendedProtectionPolicy (context.Request);
			} catch (Exception e) {
				// GetContext throws it, and the request gets no answer.
				context.SelectorException = e;
				return true;
			}

			string token;
			AuthenticationSchemes scheme = ParseHeader (header, schemes, out token);
			if (scheme != AuthenticationSchemes.Ntlm && scheme != AuthenticationSchemes.Negotiate)
				connection.CloseSecurityContext ();

			switch (scheme) {
			case AuthenticationSchemes.Basic:
				return AuthenticateBasic (context, token, schemes);
			case AuthenticationSchemes.Ntlm:
			case AuthenticationSchemes.Negotiate:
				return AuthenticateWindows (context, scheme, policy, token, schemes);
			default:
				if ((schemes & AuthenticationSchemes.Anonymous) != 0)
					return true;
				return Challenge (context, schemes);
			}
		}

		static AuthenticationSchemes ParseHeader (string header, AuthenticationSchemes schemes, out string token)
		{
			token = null;
			if (header == null)
				return AuthenticationSchemes.None;

			int end = header.IndexOfAny (new char [] { ' ', '\t' });
			if (end < 0)
				return AuthenticationSchemes.None;

			AuthenticationSchemes scheme;
			switch (header.Substring (0, end).ToLowerInvariant ()) {
			case "negotiate":
				scheme = AuthenticationSchemes.Negotiate;
				break;
			case "ntlm":
				scheme = AuthenticationSchemes.Ntlm;
				break;
			case "basic":
				scheme = AuthenticationSchemes.Basic;
				break;
			default:
				return AuthenticationSchemes.None;
			}

			if ((schemes & scheme) == 0)
				return AuthenticationSchemes.None;
			if ((scheme & WindowsSchemes) != 0 && !SspiServerContext.IsSupported)
				return AuthenticationSchemes.None;

			token = header.Substring (end).Trim ();
			return scheme;
		}

		static bool AuthenticateBasic (HttpListenerContext context, string token, AuthenticationSchemes schemes)
		{
			string text;
			try {
				text = Encoding.Default.GetString (Convert.FromBase64String (token));
			} catch (FormatException) {
				return Refuse (context, HttpStatusCode.InternalServerError);
			}

			int colon = text.IndexOf (':');
			if (colon < 0)
				return Refuse (context, HttpStatusCode.BadRequest);

			context.SetIdentity (new GenericPrincipal (
				new HttpListenerBasicIdentity (text.Substring (0, colon), text.Substring (colon + 1)), null));
			return true;
		}

		static bool AuthenticateWindows (HttpListenerContext context, AuthenticationSchemes scheme, ExtendedProtectionPolicy policy, string token, AuthenticationSchemes schemes)
		{
			HttpConnection connection = context.Connection;
			SspiServerContext security = connection.SecurityContext;
			if (security != null && security.Scheme != scheme) {
				connection.CloseSecurityContext ();
				security = null;
			}

			byte [] incoming;
			try {
				incoming = Convert.FromBase64String (token);
			} catch (FormatException) {
				connection.CloseSecurityContext ();
				return Refuse (context, HttpStatusCode.BadRequest);
			}

			bool completed = true;
			HttpStatusCode status;
			try {
				status = Accept (context, scheme, policy, security, incoming, out completed);
			} catch (Exception) {
				// Whatever went wrong, the client is not authenticated.
				completed = true;
				status = HttpStatusCode.InternalServerError;
			}

			// Before the answer: the next request can come on another thread as soon as it is sent.
			if (completed)
				connection.CloseSecurityContext ();

			if (status == HttpStatusCode.OK)
				return true;
			if (status == HttpStatusCode.Unauthorized && completed)
				return Challenge (context, schemes);
			return Refuse (context, status);
		}

		static HttpStatusCode Accept (HttpListenerContext context, AuthenticationSchemes scheme, ExtendedProtectionPolicy policy, SspiServerContext security, byte [] incoming, out bool completed)
		{
			HttpConnection connection = context.Connection;
			completed = true;

			if (security == null) {
				security = new SspiServerContext (scheme, policy, GetChannelBinding (connection, policy));
				connection.SecurityContext = security;
			}

			byte [] outgoing;
			HttpStatusCode status = security.Accept (incoming, out outgoing);
			if (status != HttpStatusCode.OK)
				return status;

			string answer = scheme == AuthenticationSchemes.Ntlm ? "NTLM" : "Negotiate";
			if (outgoing != null && outgoing.Length > 0)
				answer += " " + Convert.ToBase64String (outgoing);

			if (!security.IsCompleted) {
				completed = false;
				context.Response.Headers.AddInternal ("WWW-Authenticate", answer);
				return HttpStatusCode.Unauthorized;
			}

			if (!security.CheckServiceName (policy, connection.IsSecure, context.Listener.DefaultServiceNameStore))
				return HttpStatusCode.Unauthorized;

			WindowsPrincipal principal;
			string service_name;
			status = security.CreatePrincipal (out principal, out service_name);
			if (status != HttpStatusCode.OK)
				return status;

			// Only Kerberos proves the identity of the server.
			if (outgoing != null && outgoing.Length > 0 && security.ProtocolName == NegotiationInfoClass.Kerberos)
				context.Response.Headers.AddInternal ("WWW-Authenticate", answer);
			context.Request.ServiceName = service_name;
			context.SetIdentity (principal);
			if (context.Listener.UnsafeConnectionNtlmAuthentication && security.ProtocolName == NegotiationInfoClass.NTLM)
				connection.AuthenticatedPrincipal = principal;
			return HttpStatusCode.OK;
		}

		static ChannelBinding GetChannelBinding (HttpConnection connection, ExtendedProtectionPolicy policy)
		{
			if (policy.PolicyEnforcement == PolicyEnforcement.Never || !connection.IsSecure || policy.ProtectionScenario == ProtectionScenario.TrustedProxy)
				return null;
			return connection.GetChannelBinding ();
		}

		static bool Challenge (HttpListenerContext context, AuthenticationSchemes schemes)
		{
			var challenges = new List<string> ();
			if (SspiServerContext.IsSupported) {
				if ((schemes & AuthenticationSchemes.Negotiate) != 0)
					challenges.Add ("Negotiate");
				if ((schemes & AuthenticationSchemes.Ntlm) != 0)
					challenges.Add ("NTLM");
			}
			if ((schemes & AuthenticationSchemes.Basic) != 0)
				challenges.Add ("Basic realm=\"" + context.Listener.Realm + "\"");

			foreach (string challenge in challenges)
				context.Response.Headers.AddInternal ("WWW-Authenticate", challenge);
			return Refuse (context, challenges.Count > 0 ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden);
		}

		static bool Refuse (HttpListenerContext context, HttpStatusCode status)
		{
			try {
				context.Response.StatusCode = (int) status;
				context.Response.Close ();
			} catch (Exception) {
				// The client is gone.
				context.Connection.Close (true);
			}
			return false;
		}
	}
}
