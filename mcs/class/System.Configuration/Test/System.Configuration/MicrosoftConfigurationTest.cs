//
// MicrosoftConfigurationTest.cs
//
// Author:
//	Piery Garot <piery@garot.net>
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
using System.Configuration;
using System.Configuration.Internal;
using System.Configuration.Provider;
using System.IO;
using System.Net.Configuration;
using System.Xml;
using NUnit.Framework;
using SysConfig = System.Configuration.Configuration;

namespace MonoTests.System.Configuration
{
	using Util;

	[TestFixture]
	public class MicrosoftConfigurationTest
	{
		const string SystemConfiguration = ", System.Configuration, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a";

		class EmptyBuilder : ConfigurationBuilder
		{
		}

		class LocatedElement : XmlElement, IConfigErrorInfo
		{
			readonly string filename;

			public LocatedElement (string name, string filename)
				: base (String.Empty, name, String.Empty, new XmlDocument ())
			{
				this.filename = filename;
			}

			public string Filename {
				get { return filename; }
			}

			public int LineNumber {
				get { return 1; }
			}
		}

		class LocatedAttribute : XmlAttribute, IConfigErrorInfo
		{
			readonly LocatedElement owner;

			public LocatedAttribute (string name, string value, LocatedElement owner)
				: base (String.Empty, name, String.Empty, owner.OwnerDocument)
			{
				this.owner = owner;
				Value = value;
			}

			public string Filename {
				get { return owner.Filename; }
			}

			public int LineNumber {
				get { return owner.LineNumber; }
			}
		}

		static SysConfig Open (string exe, string machine)
		{
			var map = new ExeConfigurationFileMap ();
			map.ExeConfigFilename = exe;
			if (machine != null)
				map.MachineConfigFilename = machine;
			return ConfigurationManager.OpenMappedExeConfiguration (map, ConfigurationUserLevel.None);
		}

		static ConfigurationErrorsException Fail (string xml, string section)
		{
			ConfigurationErrorsException error = null;
			TestUtil.RunWithTempFile (file => {
				File.WriteAllText (file, xml);
				error = Assert.Throws<ConfigurationErrorsException> (() => Open (file, null).GetSection (section));
			});
			return error;
		}

		[Test]
		public void ErrorTexts ()
		{
			Assert.IsTrue (Fail ("<configuration><connectionStrings><add name=\"a\" nothing=\"c\"/></connectionStrings></configuration>", "connectionStrings").Message.StartsWith ("Unrecognized attribute 'nothing'.", StringComparison.Ordinal), "#1");
			Assert.IsTrue (Fail ("<configuration><connectionStrings><nothing/></connectionStrings></configuration>", "connectionStrings").Message.StartsWith ("Unrecognized element 'nothing'.", StringComparison.Ordinal), "#2");
			Assert.IsTrue (Assert.Throws<ConfigurationErrorsException> (() => new ConfigurationBuildersSection ().GetBuilderFromName ("nothing")).Message.StartsWith ("Configuration Builder 'nothing' was not found.", StringComparison.Ordinal), "#3");
		}

		[Test]
		public void BuilderCollection ()
		{
			var builders = new ConfigurationBuilderCollection ();
			Assert.Throws<ArgumentNullException> (() => builders.Add (null), "#1");
			Assert.Throws<ArgumentException> (() => builders.Add (new RsaProtectedConfigurationProvider ()), "#2");
			Assert.IsNull (builders ["a"], "#3");

			var builder = new EmptyBuilder ();
			builder.Initialize ("a", new NameValueCollection ());
			builders.Add (builder);
			Assert.AreSame (builder, builders ["a"], "#4");
		}

		[Test]
		[Category ("NotDotNet")]
		public void MachineConfigDeclaresImplicitSection ()
		{
			TestUtil.RunWithTempFiles ((exe, machine) => {
				File.WriteAllText (machine, "<configuration><configSections>" +
					"<section name=\"configProtectedData\" type=\"System.Configuration.ProtectedConfigurationSection" + SystemConfiguration + "\"/>" +
					"<section name=\"appSettings\" type=\"System.Configuration.AppSettingsSection" + SystemConfiguration + "\"/>" +
					"</configSections></configuration>");
				File.WriteAllText (exe, "<configuration><appSettings><add key=\"a\" value=\"b\"/></appSettings></configuration>");
				Assert.AreEqual ("b", Open (exe, machine).AppSettings.Settings ["a"].Value);
			});
		}

		[Test]
		public void ApplicationConfigDeclaresImplicitSection ()
		{
			Assert.IsTrue (Fail ("<configuration><configSections><section name=\"configProtectedData\" type=\"System.Configuration.ProtectedConfigurationSection" + SystemConfiguration + "\"/></configSections></configuration>", "appSettings").Message.StartsWith ("Section names beginning with config are reserved.", StringComparison.Ordinal));
		}

		[Test]
		public void ConnectionManagement ()
		{
			TestUtil.RunWithTempFile (file => {
				File.WriteAllText (file, "<configuration><system.net><connectionManagement><add address=\"*\" maxconnection=\"17\"/></connectionManagement></system.net></configuration>");
				var section = (ConnectionManagementSection) Open (file, null).GetSection ("system.net/connectionManagement");
				Assert.AreEqual (1, section.ConnectionManagement.Count, "#1");
				var elements = new ConnectionManagementElement [1];
				section.ConnectionManagement.CopyTo (elements, 0);
				Assert.AreEqual ("*", elements [0].Address, "#2");
				Assert.AreEqual (17, elements [0].MaxConnection, "#3");
			});
		}

		[Test]
		public void NameValueFile ()
		{
			TestUtil.RunWithTempFile (file => {
				File.WriteAllText (file, "<values><add key=\"a\" value=\"b\"/></values>");
				var section = new LocatedElement ("values", Path.Combine (Path.GetDirectoryName (Path.GetFullPath (file)), "main.config"));
				section.SetAttributeNode (new LocatedAttribute ("file", Path.GetFileName (file), section));
				var values = (NameValueCollection) new NameValueFileSectionHandler ().Create (null, null, section);
				Assert.AreEqual ("b", values ["a"]);
			});
		}

		[TestCase ("RsaProtectedConfigurationProvider")]
		[TestCase ("DataProtectionConfigurationProvider")]
		public void ProtectSection (string provider)
		{
			TestUtil.RunWithTempFile (file => {
				File.WriteAllText (file, "<configuration><appSettings><add key=\"a\" value=\"hidden value\"/></appSettings></configuration>");
				var config = Open (file, null);
				config.AppSettings.SectionInformation.ProtectSection (provider);
				config.Save ();
				Assert.IsFalse (File.ReadAllText (file).Contains ("hidden value"), "#1");

				config = Open (file, null);
				Assert.IsTrue (config.AppSettings.SectionInformation.IsProtected, "#2");
				Assert.AreEqual ("hidden value", config.AppSettings.Settings ["a"].Value, "#3");
			});
		}

		static ConfigurationSection OpenUserSection (string inApplication, string inUser, string body)
		{
			string type = typeof (ClientSettingsSection).FullName + ", " + typeof (Uri).Assembly.FullName;
			string group = "<configuration><configSections><sectionGroup name=\"userSettings\" type=\"System.Configuration.UserSettingsGroup, " + typeof (Uri).Assembly.FullName + "\">{0}</sectionGroup></configSections>{1}</configuration>";
			string section = "<section name=\"s\" type=\"" + type + "\"{0}/>";
			string application = Path.GetTempFileName (), user = Path.GetTempFileName ();
			try {
				File.WriteAllText (application, inApplication == null ? "<configuration/>" : String.Format (group, String.Format (section, inApplication), ""));
				File.WriteAllText (user, String.Format (group, String.Format (section, inUser), body));
				var map = new ExeConfigurationFileMap { ExeConfigFilename = application, RoamingUserConfigFilename = user + ".none", LocalUserConfigFilename = user };
				return ConfigurationManager.OpenMappedExeConfiguration (map, ConfigurationUserLevel.PerUserRoamingAndLocal).GetSection ("userSettings/s");
			} finally {
				File.Delete (application);
				File.Delete (user);
			}
		}

		[Test]
		public void UserSectionDeclaredAgain ()
		{
			Assert.IsNotNull (OpenUserSection ("", "", ""));
		}

		[Test]
		public void UserSectionForApplicationOnly ()
		{
			Assert.Throws<ConfigurationErrorsException> (() => OpenUserSection (null, " allowExeDefinition=\"MachineToApplication\"", "<userSettings><s/></userSettings>"));
		}
	}
}
