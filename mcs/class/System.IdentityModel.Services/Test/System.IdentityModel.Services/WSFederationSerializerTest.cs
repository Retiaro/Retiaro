using System;
using System.IdentityModel.Protocols.WSTrust;
using System.IdentityModel.Services;
using System.IdentityModel.Tokens;
using System.Xml;
using NUnit.Framework;

namespace MonoTests.System.IdentityModel.Services
{
	[TestFixture]
	public class WSFederationSerializerTest
	{
		static readonly Uri baseUrl = new Uri ("https://ip.test/ls/");
		const string Request = "<t:RequestSecurityToken xmlns:t=\"http://schemas.xmlsoap.org/ws/2005/02/trust\"><t:RequestType>http://schemas.xmlsoap.org/ws/2005/02/trust/Issue</t:RequestType><t:KeyType>http://schemas.xmlsoap.org/ws/2005/02/trust/SymmetricKey</t:KeyType><wsp:AppliesTo xmlns:wsp=\"http://schemas.xmlsoap.org/ws/2004/09/policy\"><wsa:EndpointReference xmlns:wsa=\"http://www.w3.org/2005/08/addressing\"><wsa:Address>http://other.test/</wsa:Address></wsa:EndpointReference></wsp:AppliesTo></t:RequestSecurityToken>";

		[Test]
		public void CreateRequest_FromParameters ()
		{
			var request = new WSFederationSerializer ().CreateRequest (new SignInRequestMessage (baseUrl, "http://rp.test/", "http://rp.test/reply") { Context = "c" }, new WSTrustSerializationContext ());
			Assert.AreEqual (RequestTypes.Issue, request.RequestType, "#1");
			Assert.AreEqual (KeyTypes.Bearer, request.KeyType, "#2");
			Assert.AreEqual ("http://rp.test/", request.AppliesTo.Uri.AbsoluteUri, "#3");
			Assert.AreEqual ("http://rp.test/reply", request.ReplyTo, "#4");
			Assert.AreEqual ("c", request.Context, "#5");
		}

		[Test]
		public void CreateRequest_FromXml ()
		{
			var request = new WSFederationSerializer ().CreateRequest (new SignInRequestMessage (baseUrl, "http://rp.test/") { Request = Request, Context = "c" }, new WSTrustSerializationContext ());
			Assert.AreEqual (KeyTypes.Symmetric, request.KeyType, "#1");
			Assert.AreEqual ("http://other.test/", request.AppliesTo.Uri.AbsoluteUri, "#2");
			Assert.AreEqual ("c", request.Context, "#3");
		}

		[Test]
		public void CreateResponse_RoundTrip ()
		{
			var document = new XmlDocument ();
			document.LoadXml ("<j xmlns=\"urn:x\">v</j>");
			var context = new WSTrustSerializationContext ();
			var serializer = new WSFederationSerializer ();
			var response = new RequestSecurityTokenResponse { RequestedSecurityToken = new RequestedSecurityToken (document.DocumentElement) };
			var message = new SignInResponseMessage (new Uri ("https://rp.test/"), response, serializer, context);
			var read = serializer.CreateResponse (message, context);
			Assert.AreEqual ("<j xmlns=\"urn:x\">v</j>", read.RequestedSecurityToken.SecurityTokenXml.OuterXml);
		}

		[Test]
		public void References_NotSupported ()
		{
			var message = new SignInRequestMessage (baseUrl, "http://rp.test/") { RequestPtr = "https://rp.test/r" };
			Assert.Throws<NotSupportedException> (() => new WSFederationSerializer ().CreateRequest (message, new WSTrustSerializationContext ()));
		}
	}
}
