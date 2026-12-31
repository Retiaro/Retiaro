//
// Unit tests for WebConfigurationManager outside of a web application
//

using System;
using System.Collections.Specialized;
using System.IO;
using System.Web.Configuration;
using NUnit.Framework;

namespace MonoTests.System.Web.Configuration
{
	[TestFixture]
	public class WebConfigurationManagerApplicationTest
	{
		class Reader : MarshalByRefObject
		{
			public string Read (bool webApplication)
			{
				object section = webApplication ? WebConfigurationManager.GetWebApplicationSection ("custom") : WebConfigurationManager.GetSection ("custom");
				return section == null ? null : ((NameValueCollection) section) ["name"];
			}
		}

		[Test]
		public void GetSection_ApplicationFile ()
		{
			string file = Path.GetTempFileName ();
			File.WriteAllText (file, "<configuration><configSections><section name='custom' type='System.Configuration.NameValueSectionHandler, System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'/></configSections>"
				+ "<custom><add key='name' value='value'/></custom></configuration>");
			var domain = AppDomain.CreateDomain ("config", null, new AppDomainSetup {
				ApplicationBase = AppDomain.CurrentDomain.BaseDirectory,
				ConfigurationFile = file
			});
			try {
				var reader = (Reader) domain.CreateInstanceFromAndUnwrap (typeof (Reader).Assembly.Location, typeof (Reader).FullName);
				Assert.AreEqual ("value", reader.Read (false), "#1");
				Assert.AreEqual ("value", reader.Read (true), "#2");
			} finally {
				AppDomain.Unload (domain);
				File.Delete (file);
			}
		}
	}
}
