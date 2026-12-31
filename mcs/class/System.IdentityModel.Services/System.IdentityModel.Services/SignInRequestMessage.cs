//
// SignInRequestMessage.cs: algorithms and keys of the machineKey section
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
using System.Globalization;
using System.IO;
using System.Text;

namespace System.IdentityModel.Services
{
	public class SignInRequestMessage : WSFederationMessage
	{
		static readonly string[] TimeFormats = { "yyyy-MM-ddTHH:mm:ssK", "yyyy-MM-ddTHH:mm:ss.FFFFFFFK" };

		public SignInRequestMessage (Uri baseUrl, string realm) : this (baseUrl, realm, null)
		{
		}

		public SignInRequestMessage (Uri baseUrl, string realm, string reply) : base (baseUrl, WSFederationConstants.Actions.SignIn)
		{
			if (String.IsNullOrEmpty (realm) && String.IsNullOrEmpty (reply))
				throw new WSFederationMessageException ("ID3204: A sign-in request needs a realm or a reply address.");
			SetOptionalParameter (WSFederationConstants.Parameters.Realm, realm);
			SetOptionalParameter (WSFederationConstants.Parameters.Reply, reply);
		}

		public string RequestUrl {
			get {
				var builder = new StringBuilder ();
				using (var writer = new StringWriter (builder, CultureInfo.InvariantCulture))
					Write (writer);
				return builder.ToString ();
			}
		}

		public string Federation {
			get { return GetParameter (WSFederationConstants.Parameters.Federation); }
			set { SetOptionalParameter (WSFederationConstants.Parameters.Federation, value); }
		}

		public string Reply {
			get { return GetParameter (WSFederationConstants.Parameters.Reply); }
			set { SetOptionalUriParameter (WSFederationConstants.Parameters.Reply, value); }
		}

		public string CurrentTime {
			get { return GetParameter (WSFederationConstants.Parameters.CurrentTime); }
			set {
				DateTime time;
				if (!String.IsNullOrEmpty (value) && !DateTime.TryParseExact (value, TimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out time))
					throw new ArgumentException (String.Format ("ID0010: The value '{0}' is not a date and time.", value), "value");
				SetOptionalParameter (WSFederationConstants.Parameters.CurrentTime, value);
			}
		}

		public string Freshness {
			get { return GetParameter (WSFederationConstants.Parameters.Freshness); }
			set {
				int minutes;
				if (!String.IsNullOrEmpty (value) && !Int32.TryParse (value, out minutes))
					throw new ArgumentException (String.Format ("ID0018: The value '{0}' is not an integer.", value), "value");
				SetOptionalParameter (WSFederationConstants.Parameters.Freshness, value);
			}
		}

		public string HomeRealm {
			get { return GetParameter (WSFederationConstants.Parameters.HomeRealm); }
			set { SetOptionalParameter (WSFederationConstants.Parameters.HomeRealm, value); }
		}

		public string AuthenticationType {
			get { return GetParameter (WSFederationConstants.Parameters.AuthenticationType); }
			set { SetOptionalUriParameter (WSFederationConstants.Parameters.AuthenticationType, value); }
		}

		public string Policy {
			get { return GetParameter (WSFederationConstants.Parameters.Policy); }
			set { SetOptionalUriParameter (WSFederationConstants.Parameters.Policy, value); }
		}

		public string Resource {
			get { return GetParameter (WSFederationConstants.Parameters.Resource); }
			set { SetOptionalUriParameter (WSFederationConstants.Parameters.Resource, value); }
		}

		public string Realm {
			get { return GetParameter (WSFederationConstants.Parameters.Realm); }
			set { SetOptionalUriParameter (WSFederationConstants.Parameters.Realm, value); }
		}

		public string Request {
			get { return GetParameter (WSFederationConstants.Parameters.Request); }
			set { SetOptionalParameter (WSFederationConstants.Parameters.Request, value); }
		}

		public string RequestPtr {
			get { return GetParameter (WSFederationConstants.Parameters.RequestPtr); }
			set { SetOptionalUriParameter (WSFederationConstants.Parameters.RequestPtr, value); }
		}

		protected override void Validate ()
		{
			base.Validate ();
			CheckAction (WSFederationConstants.Actions.SignIn);
			if (String.IsNullOrEmpty (Realm) && String.IsNullOrEmpty (Reply))
				throw new WSFederationMessageException ("ID3204: A sign-in request needs the parameter 'wtrealm' or 'wreply'.");
			if (!String.IsNullOrEmpty (Request) && !String.IsNullOrEmpty (RequestPtr))
				throw new WSFederationMessageException ("ID3142: The parameters 'wreq' and 'wreqptr' cannot be used together.");
		}

		public override void Write (TextWriter writer)
		{
			if (writer == null)
				throw new ArgumentNullException ("writer");
			Validate ();
			writer.Write (WriteQueryString ());
		}
	}
}
