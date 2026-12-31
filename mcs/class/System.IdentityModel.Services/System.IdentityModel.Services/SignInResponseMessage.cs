//
// SignInResponseMessage.cs: algorithms and keys of the machineKey section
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
using System.IO;

namespace System.IdentityModel.Services
{
	public class SignInResponseMessage : WSFederationMessage
	{
		public SignInResponseMessage (Uri baseUrl, string result) : base (baseUrl, WSFederationConstants.Actions.SignIn)
		{
			if (String.IsNullOrEmpty (result))
				throw new ArgumentException ("ID0006: The result cannot be null or empty.", "result");
			Result = result;
		}

		public SignInResponseMessage (Uri baseUrl, Uri resultPtr) : base (baseUrl, WSFederationConstants.Actions.SignIn)
		{
			if (resultPtr == null)
				throw new ArgumentNullException ("resultPtr");
			ResultPtr = resultPtr.AbsoluteUri;
		}

		public SignInResponseMessage (Uri baseUrl, RequestSecurityTokenResponse response, WSFederationSerializer federationSerializer, WSTrustSerializationContext context)
			: base (baseUrl, WSFederationConstants.Actions.SignIn)
		{
			if (response == null)
				throw new ArgumentNullException ("response");
			if (federationSerializer == null)
				throw new ArgumentNullException ("federationSerializer");
			if (context == null)
				throw new ArgumentNullException ("context");
			Result = federationSerializer.GetResponseAsString (response, context);
			Context = response.Context;
		}

		public string Result {
			get { return GetParameter (WSFederationConstants.Parameters.Result); }
			set { SetOptionalParameter (WSFederationConstants.Parameters.Result, value); }
		}

		public string ResultPtr {
			get { return GetParameter (WSFederationConstants.Parameters.ResultPtr); }
			set { SetOptionalUriParameter (WSFederationConstants.Parameters.ResultPtr, value); }
		}

		protected override void Validate ()
		{
			base.Validate ();
			CheckAction (WSFederationConstants.Actions.SignIn);
			if (String.IsNullOrEmpty (Result) && String.IsNullOrEmpty (ResultPtr))
				throw new WSFederationMessageException ("ID3001: A sign-in response needs the parameter 'wresult' or 'wresultptr'.");
			if (!String.IsNullOrEmpty (Result) && !String.IsNullOrEmpty (ResultPtr))
				throw new WSFederationMessageException ("ID3016: The parameters 'wresult' and 'wresultptr' cannot be used together.");
		}

		public override void Write (TextWriter writer)
		{
			if (writer == null)
				throw new ArgumentNullException ("writer");
			Validate ();
			writer.Write (WriteFormPost ());
		}
	}
}
