using System;
using System.IdentityModel.Metadata;
using System.IdentityModel.Services;
using System.IO;
using System.Linq;
using System.Xml;
using NUnit.Framework;

namespace MonoTests.System.IdentityModel.Services
{
	[TestFixture]
	public class FederationManagementTest
	{
		const string Certificate = "MIIDBTCCAe2gAwIBAgIUKZqfw5Sv9/vsyzmX8sPs3ADxVzYwDQYJKoZIhvcNAQELBQAwEjEQMA4GA1UEAwwHZXNzYWktQTAeFw0yNjEyMzEwMDU2MDZaFw0zNjEyMjgwMDU2MDZaMBIxEDAOBgNVBAMMB2Vzc2FpLUEwggEiMA0GCSqGSIb3DQEBAQUAA4IBDwAwggEKAoIBAQCt+MfUJ7sT8N8rXr4HWw6KW+go9nUYtZOpMggYH0L4OvAqYwHIncO7DERFXA/KqSi248UxmMJ4Nqb/7BxiF4FaGNEPbZS8uzWt6xXPRAZcnHIKlM/e4FLlqA1bj1wu+G7zz85fwcynIAc5ix7NvLFpCX9ZC374Wj8vmPPocxMPD0qj6qlVQOQZHvJtPFJGS7GAmLDPe+oghmC2qkk74NHix2NYA1TfGcnlGvmkRU5SXLI+IKwbdTNT21a05nDNDKsEu6UXPdWA6L+uIun7W1DOcag717G6AVNpQnRqoK2mg+sd3zOc8sOnN+Grjzm2TofeCAzqgwmNgOfEzaemK6JfAgMBAAGjUzBRMB0GA1UdDgQWBBR8D3ObTPtALVAil2h+mG4v3a0d1zAfBgNVHSMEGDAWgBR8D3ObTPtALVAil2h+mG4v3a0d1zAPBgNVHRMBAf8EBTADAQH/MA0GCSqGSIb3DQEBCwUAA4IBAQAn26vBWZodIBH+SyXEnUUXEp5DhPUpp+nzwm26xr8mp4iWoG7a98JBtySOOBlr2dgtCif7BWgNvs3Us01VzxYphF+NPrPSY2tsDaneO/JkC+q8waWLf/RsCKajHbw2yGpdyxn1yjynK4dClaRpBlC1uOcnMYtuqy9SMnrN3RQufW+d/8ouCbT28jikPQnuSNIqzGOvtjwapaAYYfW6WLI26PUuZlMwcepPU84kKauCTy2mURAcEctdoGoyBq7+iB1pXkAIU+GTtRMTb9PtzFLwgj9L9vW1f1B8RaWAZ9nEORShLhaIYQ4zj051c+KzrkCTEY6TlykktsLbTepJS5Tv";
		const string Thumbprint = "FA0108B490D5353562A36D27644AEB1B464E0388";
		const string Registry = "System.IdentityModel.Tokens.ConfigurationBasedIssuerNameRegistry, System.IdentityModel, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";

		static XmlReader CreateMetadata (string role = "SecurityTokenServiceType")
		{
			return Read ("<EntityDescriptor xmlns='urn:oasis:names:tc:SAML:2.0:metadata' entityID='http://ip.test/' xmlns:fed='http://docs.oasis-open.org/wsfed/federation/200706'>"
				+ "<RoleDescriptor xmlns:xsi='http://www.w3.org/2001/XMLSchema-instance' xsi:type='fed:" + role + "' protocolSupportEnumeration='http://docs.oasis-open.org/wsfed/federation/200706'>"
				+ "<KeyDescriptor use='signing'><KeyInfo xmlns='http://www.w3.org/2000/09/xmldsig#'><X509Data><X509Certificate>" + Certificate + "</X509Certificate></X509Data></KeyInfo></KeyDescriptor>"
				+ (role == "SecurityTokenServiceType" ? "<fed:ClaimTypesOffered><auth:ClaimType xmlns:auth='http://docs.oasis-open.org/wsfed/authorization/200706' Uri='urn:name'/></fed:ClaimTypesOffered><fed:SecurityTokenServiceEndpoint><EndpointReference xmlns='http://www.w3.org/2005/08/addressing'><Address>https://ip.test/</Address></EndpointReference></fed:SecurityTokenServiceEndpoint>" : "")
				+ "</RoleDescriptor></EntityDescriptor>");
		}

		static XmlReader Read (string xml)
		{
			return XmlReader.Create (new StringReader (xml));
		}

		static XmlDocument Update (string configuration, bool claims)
		{
			var document = new XmlDocument ();
			document.Load (FederationManagement.UpdateIdentityProviderTrustInfo (CreateMetadata (), Read (configuration), claims));
			return document;
		}

		static string Configure (string registry)
		{
			return "<configuration><system.identityModel><identityConfiguration>" + registry + "</identityConfiguration></system.identityModel></configuration>";
		}

		[Test]
		public void Update_EmptyConfiguration ()
		{
			var document = Update ("<configuration/>", true);
			var issuer = (XmlElement) document.SelectSingleNode ("/configuration/system.identityModel/identityConfiguration/issuerNameRegistry/trustedIssuers/add");
			Assert.AreEqual (Thumbprint, issuer.GetAttribute ("thumbprint"), "#1");
			Assert.AreEqual ("http://ip.test/", issuer.GetAttribute ("name"), "#2");
			var claim = (XmlElement) document.SelectSingleNode ("/configuration/system.identityModel/identityConfiguration/applicationService/claimTypeRequired/claimType");
			Assert.AreEqual ("urn:name", claim.GetAttribute ("type"), "#3");
		}

		[Test]
		public void Update_ReplacesOldKey ()
		{
			var document = Update (Configure ("<issuerNameRegistry type='" + Registry + "'><trustedIssuers><add thumbprint='00' name='http://ip.test/'/><add thumbprint='11' name='other'/></trustedIssuers></issuerNameRegistry>"), false);
			var issuers = document.SelectNodes ("//trustedIssuers/add");
			Assert.AreEqual (2, issuers.Count, "#1");
			Assert.AreEqual ("11", ((XmlElement) issuers [0]).GetAttribute ("thumbprint"), "#2");
			Assert.AreEqual (Thumbprint, ((XmlElement) issuers [1]).GetAttribute ("thumbprint"), "#3");
			Assert.IsNull (document.SelectSingleNode ("//applicationService"), "#4");
		}

		[Test]
		public void Update_OtherRegistry ()
		{
			var document = Update (Configure ("<issuerNameRegistry type='X, Y'><a/></issuerNameRegistry>"), false);
			Assert.AreEqual ("<a />", document.SelectSingleNode ("//issuerNameRegistry").InnerXml);
		}

		[Test]
		public void Update_Null ()
		{
			Assert.Throws<ArgumentNullException> (() => FederationManagement.UpdateIdentityProviderTrustInfo (null, Read ("<configuration/>"), false), "#1");
			Assert.Throws<ArgumentNullException> (() => FederationManagement.UpdateIdentityProviderTrustInfo (CreateMetadata (), null, false), "#2");
		}

		[Test]
		public void CreateApplicationMetadata ()
		{
			var metadata = (EntityDescriptor) new MetadataSerializer ().ReadMetadata (FederationManagement.CreateApplicationFederationMetadata (new Uri ("https://rp.test/"), null, null, ApplicationType.AspNetWebApplication, null));
			Assert.AreEqual ("https://rp.test/", metadata.EntityId.Id, "#1");
			var descriptor = (ApplicationServiceDescriptor) metadata.RoleDescriptors.First ();
			Assert.AreEqual (1, descriptor.PassiveRequestorEndpoints.Count, "#2");
			Assert.AreEqual (1, descriptor.Endpoints.Count, "#3");
			Assert.AreEqual (1, descriptor.TargetScopes.Count, "#4");
		}
	}
}
