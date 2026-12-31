//
// WSFederationMessage.cs: algorithms and keys of the machineKey section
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
using System.Collections.Specialized;
using System.Web;

namespace System.IdentityModel.Services
{
	public abstract class WSFederationMessage : FederationMessage
	{
		public WSFederationMessage (Uri baseUrl, string action) : base (baseUrl)
		{
			if (String.IsNullOrEmpty (action))
				throw new ArgumentException ("ID0006: The action cannot be null or empty.", "action");
			SetParameter (WSFederationConstants.Parameters.Action, action);
		}

		public string Context {
			get { return GetParameter (WSFederationConstants.Parameters.Context); }
			set { SetOptionalParameter (WSFederationConstants.Parameters.Context, value); }
		}

		public string Encoding {
			get { return GetParameter (WSFederationConstants.Parameters.Encoding); }
			set { SetOptionalParameter (WSFederationConstants.Parameters.Encoding, value); }
		}

		public string Action {
			get { return GetParameter (WSFederationConstants.Parameters.Action); }
			set { SetParameter (WSFederationConstants.Parameters.Action, value); }
		}

		internal void CheckAction (string expected)
		{
			if (Action != expected)
				throw new InvalidOperationException (String.Format ("ID3000: The action '{0}' is not valid for this message. The expected action is '{1}'.", Action, expected));
		}

		public static WSFederationMessage CreateFromUri (Uri requestUri)
		{
			if (requestUri == null)
				throw new ArgumentNullException ("requestUri");

			WSFederationMessage message;
			if (!TryCreateFromUri (requestUri, out message))
				throw new WSFederationMessageException (String.Format ("ID3094: The URL '{0}' does not contain a WS-Federation message.", requestUri));
			return message;
		}

		public static bool TryCreateFromUri (Uri requestUri, out WSFederationMessage fedMsg)
		{
			if (requestUri == null)
				throw new ArgumentNullException ("requestUri");

			fedMsg = CreateMessage (GetBaseUrl (requestUri), ParseQueryString (requestUri));
			return fedMsg != null;
		}

		public static WSFederationMessage CreateFromNameValueCollection (Uri baseUrl, NameValueCollection collection)
		{
			if (baseUrl == null)
				throw new ArgumentNullException ("baseUrl");
			if (collection == null)
				throw new ArgumentNullException ("collection");
			return CreateMessage (baseUrl, collection);
		}

		public static WSFederationMessage CreateFromFormPost (HttpRequestBase request)
		{
			if (request == null)
				throw new ArgumentNullException ("request");
			return CreateMessage (GetBaseUrl (request.Url), request.Unvalidated.Form);
		}

		static WSFederationMessage CreateMessage (Uri baseUrl, NameValueCollection collection)
		{
			WSFederationMessage message;
			string action = collection [WSFederationConstants.Parameters.Action];

			switch (action) {
			case null:
			case "":
				return null;
			case WSFederationConstants.Actions.Attribute:
				message = new AttributeRequestMessage (baseUrl);
				break;
			case WSFederationConstants.Actions.Pseudonym:
				message = new PseudonymRequestMessage (baseUrl);
				break;
			case WSFederationConstants.Actions.SignIn:
				string result = collection [WSFederationConstants.Parameters.Result];
				string resultPtr = collection [WSFederationConstants.Parameters.ResultPtr];
				if (!String.IsNullOrEmpty (result) && !String.IsNullOrEmpty (resultPtr))
					throw new WSFederationMessageException ("ID3016: The parameters 'wresult' and 'wresultptr' cannot be used together.");
				if (!String.IsNullOrEmpty (result)) {
					message = new SignInResponseMessage (baseUrl, result);
				} else if (!String.IsNullOrEmpty (resultPtr)) {
					message = new SignInResponseMessage (baseUrl, new Uri (resultPtr));
				} else {
					message = new SignInRequestMessage (baseUrl, collection [WSFederationConstants.Parameters.Realm], collection [WSFederationConstants.Parameters.Reply]);
				}
				break;
			case WSFederationConstants.Actions.SignOut:
				message = new SignOutRequestMessage (baseUrl);
				break;
			case WSFederationConstants.Actions.SignOutCleanup:
				message = new SignOutCleanupRequestMessage (baseUrl);
				break;
			default:
				throw new WSFederationMessageException (String.Format ("ID3014: The action '{0}' is not supported.", action));
			}

			foreach (string name in collection)
				if (!String.IsNullOrEmpty (collection [name]))
					message.SetParameter (name, collection [name]);
			message.Validate ();
			return message;
		}
	}
}
