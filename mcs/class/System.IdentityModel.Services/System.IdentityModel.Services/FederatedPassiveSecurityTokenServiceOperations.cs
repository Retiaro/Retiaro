//
// FederatedPassiveSecurityTokenServiceOperations.cs: algorithms and keys of the machineKey section
//
// Authors:
//   Piery Garot <piery@garot.net>
//
// (C) 2026 Piery Garot
//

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

using System;
using System.IdentityModel.Protocols.WSTrust;
using System.Security.Claims;
using System.Text;
using System.Web;
using System.Xml;

namespace System.IdentityModel.Services
{
	public static class FederatedPassiveSecurityTokenServiceOperations
	{
		public static void ProcessRequest (HttpRequest request, ClaimsPrincipal principal, SecurityTokenService sts, HttpResponse response)
		{
			ProcessRequest (request, principal, sts, response, null);
		}

		public static void ProcessRequest (HttpRequest request, ClaimsPrincipal principal, SecurityTokenService sts, HttpResponse response, WSFederationSerializer federationSerializer)
		{
			if (request == null)
				throw new ArgumentNullException ("request");
			if (principal == null)
				throw new ArgumentNullException ("principal");
			if (sts == null)
				throw new ArgumentNullException ("sts");
			if (response == null)
				throw new ArgumentNullException ("response");

			WSFederationMessage message = WSFederationMessage.CreateFromUri (request.Url);
			var signIn = message as SignInRequestMessage;
			if (signIn != null) {
				ProcessSignInResponse (ProcessSignInRequest (signIn, principal, sts, federationSerializer), response);
				return;
			}
			var signOut = message as SignOutRequestMessage;
			if (signOut != null) {
				ProcessSignOutRequest (signOut, principal, signOut.Reply, response);
				return;
			}
			var cleanup = message as SignOutCleanupRequestMessage;
			if (cleanup != null) {
				ProcessSignOutRequest (cleanup, principal, cleanup.Reply, response);
				return;
			}
			throw new InvalidOperationException (String.Format ("The message '{0}' is not supported.", message.Action));
		}

		public static SignInResponseMessage ProcessSignInRequest (SignInRequestMessage requestMessage, ClaimsPrincipal principal, SecurityTokenService sts)
		{
			return ProcessSignInRequest (requestMessage, principal, sts, null);
		}

		public static SignInResponseMessage ProcessSignInRequest (SignInRequestMessage requestMessage, ClaimsPrincipal principal, SecurityTokenService sts, WSFederationSerializer federationSerializer)
		{
			if (requestMessage == null)
				throw new ArgumentNullException ("requestMessage");
			if (principal == null)
				throw new ArgumentNullException ("principal");
			if (sts == null)
				throw new ArgumentNullException ("sts");

			if (federationSerializer == null)
				federationSerializer = CreateSerializer (requestMessage);

			var context = new WSTrustSerializationContext (sts.SecurityTokenServiceConfiguration.SecurityTokenHandlerCollectionManager);
			var response = sts.Issue (principal, federationSerializer.CreateRequest (requestMessage, context));
			if (String.IsNullOrEmpty (response.ReplyTo))
				throw new InvalidOperationException ("The security token service did not give a reply address.");
			return new SignInResponseMessage (new Uri (response.ReplyTo), response, federationSerializer, context) { Context = requestMessage.Context };
		}

		static WSFederationSerializer CreateSerializer (SignInRequestMessage message)
		{
			if (String.IsNullOrEmpty (message.Request))
				return new WSFederationSerializer (new WSTrust13RequestSerializer (), new WSTrust13ResponseSerializer ());
			using (var reader = XmlDictionaryReader.CreateTextReader (Encoding.UTF8.GetBytes (message.Request), XmlDictionaryReaderQuotas.Max))
				return new WSFederationSerializer (reader);
		}

		public static void ProcessSignInResponse (SignInResponseMessage signInResponseMessage, HttpResponse httpResponse)
		{
			if (signInResponseMessage == null)
				throw new ArgumentNullException ("signInResponseMessage");
			if (httpResponse == null)
				throw new ArgumentNullException ("httpResponse");
			signInResponseMessage.Write (httpResponse.Output);
			httpResponse.Flush ();
			httpResponse.End ();
		}

		public static void ProcessSignOutRequest (FederationMessage requestMessage, ClaimsPrincipal principal, string reply, HttpResponse httpResponse)
		{
			if (requestMessage == null)
				throw new ArgumentNullException ("requestMessage");
			if (principal == null)
				throw new ArgumentNullException ("principal");
			if (httpResponse == null)
				throw new ArgumentNullException ("httpResponse");
			if (!(requestMessage is SignOutRequestMessage) && !(requestMessage is SignOutCleanupRequestMessage))
				throw new InvalidOperationException ("The message is not a sign-out request.");

			var module = FederatedAuthentication.SessionAuthenticationModule;
			if (module != null)
				module.DeleteSessionTokenCookie ();
			if (!String.IsNullOrEmpty (reply))
				httpResponse.Redirect (reply);
		}
	}
}
