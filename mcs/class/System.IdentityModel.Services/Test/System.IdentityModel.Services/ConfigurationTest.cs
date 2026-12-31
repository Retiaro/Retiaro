using System;
using System.Configuration;
using System.IdentityModel.Services;
using System.IdentityModel.Services.Configuration;
using System.IO;
using NUnit.Framework;

namespace MonoTests.System.IdentityModel.Services
{
	[TestFixture]
	public class ConfigurationTest
	{
		const string Issuer = "<wsFederation issuer='https://ip.test/ls/' realm='http://rp.test/' custom='1'/>";

		static SystemIdentityModelServicesSection Load (string content)
		{
			string file = Path.GetTempFileName ();
			try {
				File.WriteAllText (file, "<configuration><configSections><section name='system.identityModel.services' type='" + typeof (SystemIdentityModelServicesSection).AssemblyQualifiedName + "'/></configSections><system.identityModel.services>" + content + "</system.identityModel.services></configuration>");
				var configuration = ConfigurationManager.OpenMappedExeConfiguration (new ExeConfigurationFileMap { ExeConfigFilename = file }, ConfigurationUserLevel.None);
				return (SystemIdentityModelServicesSection) configuration.GetSection ("system.identityModel.services");
			} finally {
				File.Delete (file);
			}
		}

		[Test]
		public void Elements ()
		{
			var elements = Load ("<federationConfiguration name='a'>" + Issuer + "<x/><y/></federationConfiguration>").FederationConfigurationElements;
			var element = elements.GetElement ("a");
			Assert.AreEqual ("https://ip.test/ls/", element.WsFederation.Issuer, "#1");
			Assert.AreEqual ("1", element.WsFederation.CustomAttributes ["custom"], "#2");
			Assert.AreEqual ("x", element.CustomElement.Name, "#3");
			Assert.IsTrue (element.IsConfigured, "#4");
			Assert.IsNull (elements.GetElement (""), "#5");
			Assert.Throws<InvalidOperationException> (() => elements.GetElement ("b"), "#6");
		}

		[Test]
		public void Elements_Invalid ()
		{
			Assert.Throws<ConfigurationErrorsException> (() => Load ("<federationConfiguration name='a'/><federationConfiguration name='a'/>"), "#1");
			Assert.Throws<ConfigurationErrorsException> (() => Load ("<federationConfiguration><wsFederation issuer='https://ip.test/'/></federationConfiguration>"), "#2");
		}

		[Test]
		public void CookieHandler_Settings ()
		{
			var element = Load ("<federationConfiguration><cookieHandler name='N' path='/p' requireSsl='false' persistentSessionLifetime='1:0:0'><chunkedCookieHandler chunkSize='1234'/></cookieHandler></federationConfiguration>").FederationConfigurationElements.GetElement ("");
			var handler = (ChunkedCookieHandler) element.CookieHandler.GetConfiguredCookieHandler ();
			Assert.AreEqual ("N", handler.Name, "#1");
			Assert.AreEqual ("/p", handler.Path, "#2");
			Assert.IsFalse (handler.RequireSsl, "#3");
			Assert.AreEqual (TimeSpan.FromHours (1), handler.PersistentSessionLifetime, "#4");
			Assert.AreEqual (1234, handler.ChunkSize, "#5");
		}

		[Test]
		public void CookieHandler_CustomInDefaultMode ()
		{
			var element = Load ("<federationConfiguration><cookieHandler><customCookieHandler type='" + typeof (ChunkedCookieHandler).AssemblyQualifiedName + "'/></cookieHandler></federationConfiguration>").FederationConfigurationElements.GetElement ("");
			Assert.Throws<ConfigurationErrorsException> (() => element.CookieHandler.GetConfiguredCookieHandler ());
		}

		[Test]
		public void WsFederation_Defaults ()
		{
			var configuration = new WsFederationConfiguration ("https://ip.test/", "http://rp.test/");
			Assert.IsTrue (configuration.RequireHttps && configuration.PassiveRedirectEnabled, "#1");
			Assert.IsFalse (configuration.PersistentCookiesOnPassiveRedirects, "#2");
			Assert.AreEqual (2097152, configuration.XmlDictionaryReaderQuotas.MaxArrayLength, "#3");
		}
	}
}
