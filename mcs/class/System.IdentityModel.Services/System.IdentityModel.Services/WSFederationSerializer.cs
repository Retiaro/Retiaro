//
// WSFederationSerializer.cs: algorithms and keys of the machineKey section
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
using System.Text;
using System.Xml;

namespace System.IdentityModel.Services
{
	public class WSFederationSerializer
	{
		const string WSTrust13Namespace = "http://docs.oasis-open.org/ws-sx/ws-trust/200512";
		const string WSTrustFeb2005Namespace = "http://schemas.xmlsoap.org/ws/2005/02/trust";

		readonly WSTrustRequestSerializer requestSerializer;
		readonly WSTrustResponseSerializer responseSerializer;

		public WSFederationSerializer () : this (new WSTrustFeb2005RequestSerializer (), new WSTrustFeb2005ResponseSerializer ())
		{
		}

		public WSFederationSerializer (XmlDictionaryReader reader)
		{
			if (reader == null)
				throw new ArgumentNullException ("reader");

			reader.MoveToContent ();
			switch (reader.NamespaceURI) {
			case WSTrust13Namespace:
				requestSerializer = new WSTrust13RequestSerializer ();
				responseSerializer = new WSTrust13ResponseSerializer ();
				break;
			case WSTrustFeb2005Namespace:
				requestSerializer = new WSTrustFeb2005RequestSerializer ();
				responseSerializer = new WSTrustFeb2005ResponseSerializer ();
				break;
			default:
				throw new InvalidOperationException (String.Format ("ID5004: The namespace '{0}' is not a WS-Trust namespace.", reader.NamespaceURI));
			}
		}

		public WSFederationSerializer (WSTrustRequestSerializer requestSerializer, WSTrustResponseSerializer responseSerializer)
		{
			if (requestSerializer == null)
				throw new ArgumentNullException ("requestSerializer");
			if (responseSerializer == null)
				throw new ArgumentNullException ("responseSerializer");
			this.requestSerializer = requestSerializer;
			this.responseSerializer = responseSerializer;
		}

		static XmlDictionaryReader CreateReader (string text)
		{
			return XmlDictionaryReader.CreateTextReader (Encoding.UTF8.GetBytes (text), XmlDictionaryReaderQuotas.Max);
		}

		public virtual RequestSecurityToken CreateRequest (FederationMessage message, WSTrustSerializationContext context)
		{
			if (message == null)
				throw new ArgumentNullException ("message");
			if (context == null)
				throw new ArgumentNullException ("context");
			var signIn = message as SignInRequestMessage;
			if (signIn == null)
				throw new ArgumentException ("ID3005: The message is not a sign-in request.", "message");

			string text = signIn.Request;
			if (String.IsNullOrEmpty (text) && !String.IsNullOrEmpty (signIn.RequestPtr))
				text = GetReferencedRequest (signIn.RequestPtr);

			RequestSecurityToken request;
			if (String.IsNullOrEmpty (text)) {
				request = requestSerializer.CreateRequestSecurityToken ();
				request.RequestType = RequestTypes.Issue;
			} else {
				using (var reader = CreateReader (text))
					request = requestSerializer.ReadXml (reader, context);
			}

			if (String.IsNullOrEmpty (request.KeyType))
				request.KeyType = KeyTypes.Bearer;
			if (String.IsNullOrEmpty (request.Context) && !String.IsNullOrEmpty (signIn.Context))
				request.Context = signIn.Context;
			if (request.AppliesTo == null && !String.IsNullOrEmpty (signIn.Realm))
				request.AppliesTo = new EndpointReference (signIn.Realm);
			if (String.IsNullOrEmpty (request.ReplyTo))
				request.ReplyTo = signIn.Reply ?? String.Empty;
			if (String.IsNullOrEmpty (request.AuthenticationType) && !String.IsNullOrEmpty (signIn.AuthenticationType))
				request.AuthenticationType = signIn.AuthenticationType;
			return request;
		}

		public virtual RequestSecurityTokenResponse CreateResponse (FederationMessage message, WSTrustSerializationContext context)
		{
			if (message == null)
				throw new ArgumentNullException ("message");
			if (context == null)
				throw new ArgumentNullException ("context");
			var signIn = message as SignInResponseMessage;
			if (signIn == null)
				throw new ArgumentException ("ID3005: The message is not a sign-in response.", "message");

			string text = signIn.Result;
			if (String.IsNullOrEmpty (text) && !String.IsNullOrEmpty (signIn.ResultPtr))
				text = GetReferencedResult (signIn.ResultPtr);

			using (var reader = CreateReader (text))
				return responseSerializer.ReadXml (reader, context);
		}

		public virtual string GetReferencedRequest (string wreqptr)
		{
			throw new NotSupportedException ("ID3210: The parameter 'wreqptr' is not supported. Override GetReferencedRequest to support it.");
		}

		public virtual string GetReferencedResult (string wresultptr)
		{
			throw new NotSupportedException ("ID3210: The parameter 'wresultptr' is not supported. Override GetReferencedResult to support it.");
		}

		static string Serialize (Action<XmlWriter> write)
		{
			var builder = new StringBuilder ();
			using (var writer = XmlWriter.Create (builder, new XmlWriterSettings { OmitXmlDeclaration = true }))
				write (writer);
			return builder.ToString ();
		}

		public virtual string GetRequestAsString (RequestSecurityToken request, WSTrustSerializationContext context)
		{
			if (request == null)
				throw new ArgumentNullException ("request");
			if (context == null)
				throw new ArgumentNullException ("context");
			return Serialize (writer => requestSerializer.WriteXml (request, writer, context));
		}

		public virtual string GetResponseAsString (RequestSecurityTokenResponse response, WSTrustSerializationContext context)
		{
			if (response == null)
				throw new ArgumentNullException ("response");
			if (context == null)
				throw new ArgumentNullException ("context");
			return Serialize (writer => responseSerializer.WriteXml (response, writer, context));
		}

		public virtual bool CanReadRequest (string trustMessage)
		{
			if (String.IsNullOrEmpty (trustMessage))
				return false;
			try {
				using (var reader = CreateReader (trustMessage))
					return requestSerializer.CanRead (reader);
			} catch (XmlException) {
				return false;
			}
		}

		public virtual bool CanReadResponse (string trustMessage)
		{
			if (String.IsNullOrEmpty (trustMessage))
				return false;
			try {
				using (var reader = CreateReader (trustMessage))
					return responseSerializer.CanRead (reader);
			} catch (XmlException) {
				return false;
			}
		}
	}
}
