//
// System.Configuration.ConfigurationManagerTest.cs - Unit tests
// for System.Configuration.ConfigurationManager.
//
// Author:
//	Chris Toshok  <toshok@ximian.com>
//	Atsushi Enomoto  <atsushi@ximian.com>
//
// Copyright (C) 2005-2006 Novell, Inc (http://www.novell.com)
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
using System.Collections;
using System.Collections.Specialized;
using System.Configuration;
using System.Net.Configuration;
using System.IO;
using NUnit.Framework;
using NUnit.Framework.Constraints;
using SysConfig = System.Configuration.Configuration;
using System.Runtime.InteropServices;
using System.Reflection;

namespace MonoTests.System.Configuration {
	using Util;

	[TestFixture]
	public class ConfigurationManagerTest
	{
		private string originalCurrentDir;
		private string tempFolder;

		[SettingsProviderAttribute(typeof(LocalFileSettingsProvider))]
		private class TestSettingsLocal : ApplicationSettingsBase
		{
			[UserScopedSetting()]
			[DefaultSettingValue("0")]
			public int TestValue
			{
				get { return ((int)this["TestValue"]); }
				set { this["TestValue"] = (int)value; }
			}
			public TestSettingsLocal(int val) { TestValue = val; }
		}

		[SettingsProviderAttribute(typeof(LocalFileSettingsProvider))]
		private class TestSettingsRoaming : ApplicationSettingsBase
		{
			[UserScopedSetting()]
			[SettingsManageabilityAttribute(SettingsManageability.Roaming)]
			[DefaultSettingValue("0")]
			public int TestValue
			{
				get { return ((int)this["TestValue"]); }
				set { this["TestValue"] = (int)value; }
			}
			public TestSettingsRoaming(int val) { TestValue = val; }
		}

		[SetUp]
		public void SetUp ()
		{
			originalCurrentDir = Directory.GetCurrentDirectory ();
			tempFolder = Path.Combine (Path.GetTempPath (), this.GetType ().FullName);
			if (!Directory.Exists (tempFolder))
				Directory.CreateDirectory (tempFolder);
		}

		[TearDown]
		public void TearDown ()
		{
			Directory.SetCurrentDirectory (originalCurrentDir);
			if (Directory.Exists (tempFolder))
				Directory.Delete (tempFolder, true);
		}
		
		[Test]
		public void CollectionsOfMachineConfigAreInherited ()
		{
			const string sections = @"<configSections>
				<section name='appSettings' type='System.Configuration.AppSettingsSection, System.Configuration, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a' />
				<section name='connectionStrings' type='System.Configuration.ConnectionStringsSection, System.Configuration, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a' />
				</configSections>";
			var map = new ExeConfigurationFileMap ();
			map.MachineConfigFilename = Path.Combine (tempFolder, "inherited-machine.config");
			map.ExeConfigFilename = Path.Combine (tempFolder, "inherited-exe.config");
			File.WriteAllText (map.MachineConfigFilename, "<configuration>" + sections + @"
				<appSettings><add key='m' value='machine'/><add key='both' value='machine'/><add key='gone' value='machine'/></appSettings>
				<connectionStrings><add name='cm' connectionString='machine'/></connectionStrings></configuration>");
			File.WriteAllText (map.ExeConfigFilename, @"<configuration>
				<appSettings><add key='e' value='exe'/><add key='both' value='exe'/><remove key='gone'/></appSettings>
				<connectionStrings><add name='ce' connectionString='exe'/></connectionStrings></configuration>");

			SysConfig config = ConfigurationManager.OpenMappedExeConfiguration (map, ConfigurationUserLevel.None);
			KeyValueConfigurationCollection settings = config.AppSettings.Settings;
			Assert.AreEqual ("exe", settings ["e"].Value, "#1");
			Assert.IsNotNull (settings ["m"], "#2");
			Assert.AreEqual ("machine", settings ["m"].Value, "#3");
			Assert.AreEqual ("exe", settings ["both"].Value, "#4");
			Assert.IsNull (settings ["gone"], "#5");
			Assert.IsNotNull (config.ConnectionStrings.ConnectionStrings ["cm"], "#6");
			Assert.IsNotNull (config.ConnectionStrings.ConnectionStrings ["ce"], "#7");

			settings.Add ("new", "exe");
			config.Save (ConfigurationSaveMode.Modified);
			string saved = File.ReadAllText (map.ExeConfigFilename);
			Assert.IsTrue (saved.Contains ("\"new\""), "#8");
			Assert.IsFalse (saved.Contains ("\"m\""), "#9");
		}

		const string SomeSections = @"<configSections>
			<section name='appSettings' type='System.Configuration.AppSettingsSection, System.Configuration, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a' />
			<section name='connectionStrings' type='System.Configuration.ConnectionStringsSection, System.Configuration, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a' />
			</configSections>";

		SysConfig OpenMapped (string machine, string exe, out string exeFile)
		{
			var map = new ExeConfigurationFileMap ();
			map.MachineConfigFilename = Path.Combine (tempFolder, "mapped-machine.config");
			map.ExeConfigFilename = exeFile = Path.Combine (tempFolder, "mapped-exe.config");
			File.WriteAllText (map.MachineConfigFilename, "<configuration>" + machine + "</configuration>");
			File.WriteAllText (map.ExeConfigFilename, "<configuration>" + exe + "</configuration>");
			return ConfigurationManager.OpenMappedExeConfiguration (map, ConfigurationUserLevel.None);
		}

		[Test]
		public void ConfigSourceWithMachineConfig ()
		{
			File.WriteAllText (Path.Combine (tempFolder, "source-a.config"), "<appSettings><add key='a' value='source'/></appSettings>");
			File.WriteAllText (Path.Combine (tempFolder, "source-c.config"), "<connectionStrings><add name='c' connectionString='source'/></connectionStrings>");
			const string exe = "<appSettings configSource='source-a.config'/><connectionStrings configSource='source-c.config'/>";
			const string values = "<appSettings><add key='m' value='machine'/></appSettings><connectionStrings><add name='cm' connectionString='machine'/></connectionStrings>";
			string file;

			foreach (string machine in new [] { SomeSections, SomeSections + values }) {
				SysConfig config = OpenMapped (machine, exe, out file);
				Assert.AreEqual ("source", config.AppSettings.Settings ["a"].Value, "#1");
				Assert.AreEqual ("source", config.ConnectionStrings.ConnectionStrings ["c"].ConnectionString, "#2");
			}
		}

		[Test]
		public void SaveUnchangedKeepsFile ()
		{
			string file;
			SysConfig config = OpenMapped (SomeSections, "<!-- kept --><appSettings/>", out file);
			Assert.AreEqual (0, config.AppSettings.Settings.Count, "#1");
			config.Save (ConfigurationSaveMode.Modified);
			Assert.IsTrue (File.ReadAllText (file).Contains ("<!-- kept -->"), "#2");
		}

		[Test]
		public void DuplicateOfMachineConfig ()
		{
			string file;
			SysConfig config = OpenMapped (SomeSections + "<connectionStrings><add name='x' connectionString='machine'/></connectionStrings>",
				"<connectionStrings><add name='x' connectionString='exe'/></connectionStrings>", out file);
			Assert.Throws<ConfigurationErrorsException> (() => config.GetSection ("connectionStrings"), "#1");

			config = OpenMapped (SomeSections + "<connectionStrings><add name='x' connectionString='machine'/></connectionStrings>",
				"<connectionStrings><remove name='x'/><add name='x' connectionString='exe'/></connectionStrings>", out file);
			Assert.AreEqual ("exe", config.ConnectionStrings.ConnectionStrings ["x"].ConnectionString, "#2");
		}

		[Test]
		public void SectionsMissingInOldMachineConfig ()
		{
			if (RuntimeInformation.FrameworkDescription.StartsWith (".NET Framework", StringComparison.Ordinal))
				Assert.Ignore ("Only for files made by Mono.");

			string file;
			SysConfig config = OpenMapped (SomeSections, @"
				<System.Windows.Forms.ApplicationConfigurationSection><add key='DpiAwareness' value='PerMonitorV2'/></System.Windows.Forms.ApplicationConfigurationSection>
				<system.runtime.serialization><dataContractSerializer/></system.runtime.serialization>
				<appSettings><add key='a' value='exe'/></appSettings>", out file);
			Assert.AreEqual ("exe", config.AppSettings.Settings ["a"].Value, "#1");
			var forms = (AppSettingsSection) config.GetSection ("System.Windows.Forms.ApplicationConfigurationSection");
			Assert.AreEqual ("PerMonitorV2", forms.Settings ["DpiAwareness"].Value, "#2");

			const string serializer = "system.runtime.serialization/dataContractSerializer";
			const string type = "System.Runtime.Serialization.Configuration.DataContractSerializerSection";
			foreach (string exe in new [] { "<system.runtime.serialization><dataContractSerializer/></system.runtime.serialization>", "" }) {
				config = OpenMapped (SomeSections, exe, out file);
				Assert.AreEqual (type, config.GetSection (serializer).GetType ().FullName, "#3");
				Assert.IsNotNull (config.GetSectionGroup ("system.runtime.serialization"), "#4");
			}

			string machine = Path.Combine (tempFolder, "mapped-machine.config");
			foreach (ConfigurationSaveMode mode in new [] { ConfigurationSaveMode.Modified, ConfigurationSaveMode.Minimal, ConfigurationSaveMode.Full }) {
				foreach (bool useGroup in new [] { false, true }) {
					string id = "#5 " + mode + " " + useGroup;
					config = OpenMapped (SomeSections, "", out file);
					config.GetSection (serializer);
					config.AppSettings.Settings.Add ("e", "exe");
					config.Save (mode);

					for (int i = 0; i < 2; i++) {
						config = ConfigurationManager.OpenMappedMachineConfiguration (new ConfigurationFileMap (machine));
						if (useGroup)
							Assert.AreEqual (1, config.GetSectionGroup ("system.runtime.serialization").Sections.Count, id);
						config.AppSettings.Settings.Add ("k" + i, "machine");
						config.Save (mode);
					}

					var map = new ExeConfigurationFileMap { MachineConfigFilename = machine, ExeConfigFilename = file };
					config = ConfigurationManager.OpenMappedExeConfiguration (map, ConfigurationUserLevel.None);
					Assert.AreEqual (type, config.GetSection (serializer).GetType ().FullName, id);
					Assert.AreEqual ("exe", config.AppSettings.Settings ["e"].Value, id);
					config = ConfigurationManager.OpenMappedMachineConfiguration (new ConfigurationFileMap (machine));
					Assert.AreEqual ("k0,k1", string.Join (",", config.AppSettings.Settings.AllKeys), id);
				}
			}
		}

		[Test]
		public void SaveWithOldMachineConfig ()
		{
			if (RuntimeInformation.FrameworkDescription.StartsWith (".NET Framework", StringComparison.Ordinal))
				Assert.Ignore ("Only for files made by Mono.");

			const string group = "system.runtime.serialization";
			const string serializer = group + "/dataContractSerializer";
			string file, machine = Path.Combine (tempFolder, "mapped-machine.config");
			OpenMapped (SomeSections, "", out file);
			var map = new ConfigurationFileMap (machine);
			string before = File.ReadAllText (machine);
			SysConfig config = ConfigurationManager.OpenMappedMachineConfiguration (map);
			Assert.AreEqual (1, config.GetSectionGroup (group).Sections.Count, "#1");
			config.Save (ConfigurationSaveMode.Modified);
			Assert.AreEqual (before, File.ReadAllText (machine), "#2");

			config.Save (ConfigurationSaveMode.Full);
			config.Sections.Add ("first", new AppSettingsSection ());
			config.Save ();
			config.GetSectionGroup (group).Sections.Add ("second", new AppSettingsSection ());
			config.Save ();
			config.Sections.Add ("third", new AppSettingsSection ());
			config.Save ();

			config = ConfigurationManager.OpenMappedMachineConfiguration (map);
			foreach (string name in new [] { "first", group + "/second", "third", serializer })
				Assert.IsNotNull (config.GetSection (name), "#3 " + name);

			const string declaration = "<section name=\"dataContractSerializer\" type=\"System.Runtime.Serialization.Configuration.DataContractSerializerSection, System.Runtime.Serialization, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089\" />";
			config = OpenMapped (SomeSections, "<configSections><sectionGroup name=\"" + group + "\" type=\"System.Runtime.Serialization.Configuration.SerializationSectionGroup, System.Runtime.Serialization, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089\">" + declaration + "</sectionGroup></configSections>", out file);
			config.Sections.Add ("other", new AppSettingsSection ());
			config.Save ();
			Assert.IsTrue (File.ReadAllText (file).Contains (declaration), "#4 " + File.ReadAllText (file));
		}

		[Test]
		public void OldDiagnosticsHandlerInMachineConfig ()
		{
			// .NET Framework never had this type in the machine.config of version 2.0 and later, Mono did.
			if (RuntimeInformation.FrameworkDescription.StartsWith (".NET Framework", StringComparison.Ordinal))
				Assert.Ignore ("Only for files made by Mono.");

			string file = Path.Combine (tempFolder, "old-machine.config");
			File.WriteAllText (file, @"<configuration><configSections>
				<section name='system.diagnostics' type='System.Diagnostics.DiagnosticsConfigurationHandler, System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089' />
				</configSections><system.diagnostics><trace autoflush='true' /></system.diagnostics></configuration>");

			SysConfig config = ConfigurationManager.OpenMappedMachineConfiguration (new ConfigurationFileMap (file));
			ConfigurationSection section = config.GetSection ("system.diagnostics");
			Assert.AreEqual ("System.Diagnostics.SystemDiagnosticsSection", section.GetType ().FullName, "#1");
			object trace = section.ElementInformation.Properties ["trace"].Value;
			Assert.AreEqual (true, ((ConfigurationElement) trace).ElementInformation.Properties ["autoflush"].Value, "#2");
		}

		[Test] // OpenExeConfiguration (ConfigurationUserLevel)
		[Category ("NotWorking")] // bug #323622
		public void OpenExeConfiguration1_Remote ()
		{
			AppDomain domain = null;
			string config_file;
			string config_xml = @"
				<configuration>
					<appSettings>
						<add key='anyKey' value='42' />
					</appSettings>
				</configuration>";

			config_file = Path.Combine (tempFolder, "otherConfig.noconfigext");
			File.WriteAllText (config_file, config_xml);

			try {
				AppDomainSetup setup = new AppDomainSetup();
				setup.ConfigurationFile = config_file;
				setup.ApplicationBase = AppDomain.CurrentDomain.SetupInformation.ApplicationBase;
				domain = AppDomain.CreateDomain("foo", null, setup);

				RemoteConfig config = RemoteConfig.GetInstance (domain);

				ConfigurationUserLevel userLevel = ConfigurationUserLevel.None;
				Assert.AreEqual (config_file, config.GetFilePath (userLevel));
				Assert.AreEqual ("42", config.GetSettingValue (userLevel, "anyKey"));
				Assert.AreEqual ("42", config.GetSettingValue ("anyKey"));
			} finally {
				if (domain != null)
					AppDomain.Unload (domain);
				File.Delete (config_file);
			}

			config_file = Path.Combine (tempFolder, "otherConfig.exe.config");
			File.WriteAllText (config_file, config_xml);

			try {
				AppDomainSetup setup = new AppDomainSetup();
				setup.ConfigurationFile = config_file;
				setup.ApplicationBase = AppDomain.CurrentDomain.SetupInformation.ApplicationBase;
				domain = AppDomain.CreateDomain("foo", null, setup);

				RemoteConfig config = RemoteConfig.GetInstance (domain);

				ConfigurationUserLevel userLevel = ConfigurationUserLevel.None;
				Assert.AreEqual (config_file, config.GetFilePath (userLevel));
				Assert.AreEqual ("42", config.GetSettingValue (userLevel, "anyKey"));
				Assert.AreEqual ("42", config.GetSettingValue ("anyKey"));
			} finally {
				if (domain != null)
					AppDomain.Unload (domain);
				File.Delete (config_file);
			}

			try {
				AppDomainSetup setup = new AppDomainSetup();
				setup.ConfigurationFile = config_file;
				setup.ApplicationBase = AppDomain.CurrentDomain.SetupInformation.ApplicationBase;
				domain = AppDomain.CreateDomain("foo", null, setup);

				RemoteConfig config = RemoteConfig.GetInstance (domain);

				ConfigurationUserLevel userLevel = ConfigurationUserLevel.None;
				Assert.AreEqual (config_file, config.GetFilePath (userLevel));
				Assert.IsNull (config.GetSettingValue (userLevel, "anyKey"));
				Assert.IsNull (config.GetSettingValue ("anyKey"));
			} finally {
				if (domain != null)
					AppDomain.Unload (domain);
				File.Delete (config_file);
			}
		}

		[Test] // OpenExeConfiguration (ConfigurationUserLevel)
		public void OpenExeConfiguration1_UserLevel_None ()
		{
			SysConfig config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);

			Console.WriteLine("application config path: {0}", config.FilePath);
			FileInfo fi = new FileInfo (config.FilePath);
			AssertEqualIgnoringCase (TestUtil.ThisConfigFileName, fi.Name);
		}

		[Test]
		public void OpenExeConfiguration1_UserLevel_PerUserRoaming ()
		{
			SysConfig config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoaming);
			Console.WriteLine("roaming user config path: {0}", config.FilePath);

			FileInfo fi = new FileInfo (config.FilePath);
			Assert.AreEqual ("user.config", fi.Name);

			string product_dir = Path.GetDirectoryName(Path.GetDirectoryName(config.FilePath));
			string test_dir = Path.GetDirectoryName(product_dir);

			if (Directory.Exists(product_dir))
			{
				Console.WriteLine("product directory exists, skipping test");
				return;
			}
			bool test_dir_existed = Directory.Exists(test_dir);

			var settings = new TestSettingsRoaming(42);
			settings.Save();
			Assert.IsTrue (File.Exists(config.FilePath));

			// cleanup
			Directory.Delete(product_dir, true);
			if (!test_dir_existed)
				Directory.Delete(test_dir);
		}

		[Test]
		public void OpenExeConfiguration1_UserLevel_PerUserRoamingAndLocal ()
		{
			SysConfig config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal);
			Console.WriteLine("local user config path: {0}", config.FilePath);

			FileInfo fi = new FileInfo (config.FilePath);
			Assert.AreEqual ("user.config", fi.Name);

			string product_dir = Path.GetDirectoryName(Path.GetDirectoryName(config.FilePath));
			string test_dir = Path.GetDirectoryName(product_dir);

			if (Directory.Exists(product_dir))
			{
				Console.WriteLine("product directory exists, skipping test");
				return;
			}
			bool test_dir_existed = Directory.Exists(test_dir);

			var settings = new TestSettingsLocal(42);
			settings.Save();
			Assert.IsTrue (File.Exists(config.FilePath));

			// cleanup
			Directory.Delete(product_dir, true);
			if (!test_dir_existed)
				Directory.Delete(test_dir);
		}

		[Test] // OpenExeConfiguration (String)
		public void OpenExeConfiguration2 ()
		{
			String exePath;
			SysConfig config;

			exePath = Path.Combine (tempFolder, "DoesNotExist.whatever");
			File.Create (exePath).Close ();

			config = ConfigurationManager.OpenExeConfiguration (exePath);
			Assert.AreEqual (exePath + ".config", config.FilePath, "#1");

			exePath = Path.Combine (tempFolder, "SomeExecutable.exe");
			File.Create (exePath).Close ();

			config = ConfigurationManager.OpenExeConfiguration (exePath);
			Assert.AreEqual (exePath + ".config", config.FilePath, "#2");

			exePath = Path.Combine (tempFolder, "Foo.exe.config");
			File.Create (exePath).Close ();

			config = ConfigurationManager.OpenExeConfiguration (exePath);
			Assert.AreEqual (exePath + ".config", config.FilePath, "#3");

			Directory.SetCurrentDirectory (tempFolder);

			exePath = "relative.exe";
			File.Create (Path.Combine (tempFolder, exePath)).Close ();

			//
			// The temp directory as computed by the runtime is slightly different, as
			// it will contain the full path after following links, while the test
			// below is not comprehensive enough to follow links if there are any
			// present in tempFolder
			//
			
			//config = ConfigurationManager.OpenExeConfiguration (exePath);
			//Assert.AreEqual (Path.Combine (tempFolder, exePath + ".config"), config.FilePath, "#4");
		}

		[Test] // OpenExeConfiguration (String)
		public void OpenExeConfiguration2_ExePath_Empty ()
		{
			AppDomain domain = AppDomain.CurrentDomain;

			SysConfig config = ConfigurationManager.OpenExeConfiguration (string.Empty);
			Assert.AreEqual (domain.SetupInformation.ConfigurationFile, config.FilePath);
		}

		[Test] // OpenExeConfiguration (String)
		public void OpenExeConfiguration2_ExePath_Null ()
		{
			AppDomain domain = AppDomain.CurrentDomain;

			SysConfig config = ConfigurationManager.OpenExeConfiguration (string.Empty);
			Assert.AreEqual (domain.SetupInformation.ConfigurationFile, config.FilePath);
		}

		[Test] // OpenExeConfiguration (String)
		public void OpenExeConfiguration2_ExePath_DoesNotExist ()
		{
			String exePath = Path.Combine (tempFolder, "DoesNotExist.exe");

			try {
				ConfigurationManager.OpenExeConfiguration (exePath);
				Assert.Fail ("#1");
			} catch (ConfigurationErrorsException ex) {
				// An error occurred loading a configuration file:
				// The parameter 'exePath' is invalid
				Assert.AreEqual (typeof (ConfigurationErrorsException), ex.GetType (), "#2");
				Assert.IsNull (ex.Filename, "#3");
				Assert.IsNotNull (ex.InnerException, "#4");
				Assert.AreEqual (0, ex.Line, "#5");
				Assert.IsNotNull (ex.Message, "#6");

				// The parameter 'exePath' is invalid
				ArgumentException inner = ex.InnerException as ArgumentException;
				Assert.IsNotNull (inner, "#7");
				Assert.AreEqual (typeof (ArgumentException), inner.GetType (), "#8");
				Assert.IsNull (inner.InnerException, "#9");
				Assert.IsNotNull (inner.Message, "#10");
				Assert.AreEqual ("exePath", inner.ParamName, "#11");
			}
		}

		[Test]
		public void exePath_UserLevelNone ()
		{
			string name = TestUtil.ThisApplicationPath;
			SysConfig config = ConfigurationManager.OpenExeConfiguration (name);
			Assert.AreEqual (TestUtil.ThisApplicationPath + ".config", config.FilePath);
		}

		[Test]
		public void exePath_UserLevelPerRoaming ()
		{
			SysConfig config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoaming);
			string filePath = config.FilePath;
			string applicationData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
			Assert.IsTrue (filePath.StartsWith (applicationData), "#1:" + filePath);
			Assert.AreEqual ("user.config", Path.GetFileName (filePath), "#2:" + filePath);
		}

		[Test]
		public void exePath_UserLevelPerRoamingAndLocal ()
		{
			SysConfig config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal);
			string filePath = config.FilePath;
			string applicationData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
			Assert.IsTrue (filePath.StartsWith (applicationData), "#1:" + filePath);
			Assert.AreEqual ("user.config", Path.GetFileName (filePath), "#2:" + filePath);
		}

		[Test]
		public void mapped_UserLevelNone ()
		{
			ExeConfigurationFileMap map = new ExeConfigurationFileMap ();
			map.ExeConfigFilename = "execonfig";

			SysConfig config = ConfigurationManager.OpenMappedExeConfiguration(map, ConfigurationUserLevel.None);
			Console.WriteLine("mapped application config path: {0}", config.FilePath);	

			FileInfo fi = new FileInfo (config.FilePath);
			Assert.AreEqual ("execonfig", fi.Name);

		}

		[Test]
		public void mapped_UserLevelPerRoaming ()
		{
			ExeConfigurationFileMap map = new ExeConfigurationFileMap ();
			map.ExeConfigFilename = "execonfig";
			map.RoamingUserConfigFilename = "roaminguser";

			SysConfig config = ConfigurationManager.OpenMappedExeConfiguration(map, ConfigurationUserLevel.PerUserRoaming);
			Console.WriteLine("mapped roaming user config path: {0}", config.FilePath);	

			FileInfo fi = new FileInfo (config.FilePath);
			Assert.AreEqual ("roaminguser", fi.Name);
		}

		[Test]
		[ExpectedException (typeof (ArgumentException))]
		[Category ("NotWorking")]
		public void mapped_UserLevelPerRoaming_no_execonfig ()
		{
			ExeConfigurationFileMap map = new ExeConfigurationFileMap ();
			map.RoamingUserConfigFilename = "roaminguser";

			ConfigurationManager.OpenMappedExeConfiguration (map, ConfigurationUserLevel.PerUserRoaming);
		}

		[Test]
		public void mapped_UserLevelPerRoamingAndLocal ()
		{
			ExeConfigurationFileMap map = new ExeConfigurationFileMap ();
			map.ExeConfigFilename = "execonfig";
			map.RoamingUserConfigFilename = "roaminguser";
			map.LocalUserConfigFilename = "localuser";

			SysConfig config = ConfigurationManager.OpenMappedExeConfiguration(map, ConfigurationUserLevel.PerUserRoamingAndLocal);
			Console.WriteLine("mapped local user config path: {0}", config.FilePath);	

			FileInfo fi = new FileInfo (config.FilePath);
			Assert.AreEqual ("localuser", fi.Name);
		}

		[Test]
		[ExpectedException (typeof (ArgumentException))]
		[Category ("NotWorking")]
		public void mapped_UserLevelPerRoamingAndLocal_no_execonfig ()
		{
			ExeConfigurationFileMap map = new ExeConfigurationFileMap ();
			map.RoamingUserConfigFilename = "roaminguser";
			map.LocalUserConfigFilename = "localuser";

			ConfigurationManager.OpenMappedExeConfiguration (map, ConfigurationUserLevel.PerUserRoamingAndLocal);
		}

		[Test]
		[ExpectedException (typeof (ArgumentException))]
		[Category ("NotWorking")]
		public void mapped_UserLevelPerRoamingAndLocal_no_roaminguser ()
		{
			ExeConfigurationFileMap map = new ExeConfigurationFileMap ();
			map.ExeConfigFilename = "execonfig";
			map.LocalUserConfigFilename = "localuser";

			ConfigurationManager.OpenMappedExeConfiguration (map, ConfigurationUserLevel.PerUserRoamingAndLocal);
		}

		[Test]
		public void MachineConfig ()
		{
			SysConfig config = ConfigurationManager.OpenMachineConfiguration ();
			Console.WriteLine("machine config path: {0}", config.FilePath);

			FileInfo fi = new FileInfo (config.FilePath);
			Assert.AreEqual ("machine.config", fi.Name);
		}

		[Test]
		public void mapped_MachineConfig ()
		{
			ConfigurationFileMap map = new ConfigurationFileMap ();
			map.MachineConfigFilename = "machineconfig";

			SysConfig config = ConfigurationManager.OpenMappedMachineConfiguration (map);
			Console.WriteLine("mapped machine config path: {0}", config.FilePath);

			FileInfo fi = new FileInfo (config.FilePath);
			Assert.AreEqual ("machineconfig", fi.Name);
		}

		[Test]
		public void exePath_UserLevelNone_null ()
		{
#if false
			SysConfig config = ConfigurationManager.OpenExeConfiguration (null);
			Console.WriteLine("null exe application config path: {0}", config.FilePath);	

			FileInfo fi = new FileInfo (config.FilePath);
			Assert.AreEqual (TestUtil.ThisConfigFileName, fi.Name);
#endif
		}

		static void AssertEqualIgnoringCase(string expected, string actual) {
			Assert.That(actual, new EqualConstraint(expected).IgnoreCase, string.Empty, null);
		}

		[Test]
		[Category ("NotWorking")]
		public void mapped_ExeConfiguration_null ()
		{
			SysConfig config = ConfigurationManager.OpenMappedExeConfiguration(null, ConfigurationUserLevel.None);
			Console.WriteLine("null mapped application config path: {0}", config.FilePath);

			FileInfo fi = new FileInfo (config.FilePath);
			AssertEqualIgnoringCase (TestUtil.ThisConfigFileName, fi.Name);
		}

		[Test]
		[Category ("NotWorking")]
		public void mapped_MachineConfig_null ()
		{
			SysConfig config = ConfigurationManager.OpenMappedMachineConfiguration (null);
			Console.WriteLine("null mapped machine config path: {0}", config.FilePath);

			FileInfo fi = new FileInfo (config.FilePath);
			Assert.AreEqual ("machine.config", fi.Name);
		}

		[Test]
		public void GetSectionReturnsNativeObject ()
		{
			Assert.IsTrue (ConfigurationManager.GetSection ("appSettings") is NameValueCollection);
		}

		[Test] // test for bug #78372.
		public void OpenMachineConfiguration ()
		{
			SysConfig cfg = ConfigurationManager.OpenMachineConfiguration ();
			Assert.IsTrue (cfg.Sections.Count > 0, "#1");
			ConfigurationSection s = cfg.SectionGroups ["system.net"].Sections ["connectionManagement"];
			Assert.IsNotNull (s, "#2");
			Assert.IsTrue (s is ConnectionManagementSection, "#3");
		}

		[Test]
		public void SectionCollectionEnumerator ()
		{
			SysConfig c = ConfigurationManager.OpenExeConfiguration (ConfigurationUserLevel.None);
			ConfigurationSectionCollection col =
				c.GetSectionGroup ("system.web").Sections;
			IEnumerator e = col.GetEnumerator ();
			e.MoveNext ();
			Assert.IsTrue (e.Current is ConfigurationSection);
		}

		[Test]	// Test for bug #3412
		[Category("NotWorking")]
		public void TestAddRemoveSection()
		{
			const string name = "testsection";
			var config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);

			// ensure not present
			if (config.Sections.Get(name) != null)
			{
				config.Sections.Remove(name);
			}

			// add
			config.Sections.Add(name, new TestSection());

			// remove
			var section = config.Sections.Get(name);
			Assert.IsNotNull(section);
			Assert.IsNotNull(section as TestSection);
			config.Sections.Remove(name);

			// add
			config.Sections.Add(name, new TestSection());

			// remove
			section = config.Sections.Get(name);
			Assert.IsNotNull(section);
			Assert.IsNotNull(section as TestSection);
			config.Sections.Remove(name);
		}
		
		[Test]
		public void TestFileMap ()
		{
			var name = Path.GetRandomFileName () + ".config";
			Assert.IsFalse (File.Exists (name));

			try {
				var map = new ExeConfigurationFileMap ();
				map.ExeConfigFilename = name;
			
				var config = ConfigurationManager.OpenMappedExeConfiguration (
					map, ConfigurationUserLevel.None);
				
				config.Sections.Add ("testsection", new TestSection ());
			
				config.Save ();
			
				Assert.IsTrue (File.Exists (name), "#1");
				Assert.IsTrue (File.Exists (Path.GetFullPath (name)), "#2");
			} finally {
				File.Delete (name);
			}
		}
		
		[Test]
		public void TestContext ()
		{
			var config = ConfigurationManager.OpenExeConfiguration (ConfigurationUserLevel.None);
			const string name = "testsection";

			// ensure not present
			if (config.GetSection (name) != null)
				config.Sections.Remove (name);

			var section = new TestContextSection ();

			// Can't access EvaluationContext ....
			try {
				section.TestContext (null);
				Assert.Fail ("#1");
			} catch (ConfigurationException) {
				;
			}

			// ... until it's been added to a section.
			config.Sections.Add (name, section);
			section.TestContext ("#2");

			// Remove ...
			config.Sections.Remove (name);

			// ... and it doesn't lose its context
			section.TestContext (null);
		}

		[Test]
		public void TestContext2 ()
		{
			var name = Path.GetRandomFileName () + ".config";
			Assert.IsFalse (File.Exists (name));
			
			try {
				var map = new ExeConfigurationFileMap ();
				map.ExeConfigFilename = name;
				
				var config = ConfigurationManager.OpenMappedExeConfiguration (
					map, ConfigurationUserLevel.None);
				
				config.Sections.Add ("testsection", new TestSection ());
				config.Sections.Add ("testcontext", new TestContextSection ());
				
				config.Save ();
				
				Assert.IsTrue (File.Exists (name), "#1");
			} finally {
				File.Delete (name);
			}
		}

			
		class TestSection : ConfigurationSection  {}

		class RemoteConfig : MarshalByRefObject
		{
			public static RemoteConfig GetInstance (AppDomain domain)
			{
				RemoteConfig config = (RemoteConfig) domain.CreateInstanceAndUnwrap (
					typeof (RemoteConfig).Assembly.FullName,
					typeof (RemoteConfig).FullName, new object [0]);
				return config;
			}

			public string GetFilePath (string exePath)
			{
				global::System.Configuration.Configuration config =
					ConfigurationManager.OpenExeConfiguration (exePath);
				return config.FilePath;
			}

			public string GetFilePath (ConfigurationUserLevel userLevel)
			{
				global::System.Configuration.Configuration config =
					ConfigurationManager.OpenExeConfiguration (userLevel);
				return config.FilePath;
			}

			public string GetSettingValue (string exePath, string key)
			{
				global::System.Configuration.Configuration config =
					ConfigurationManager.OpenExeConfiguration (exePath);
				return config.AppSettings.Settings [key].Value;
			}

			public string GetSettingValue (ConfigurationUserLevel userLevel, string key)
			{
				global::System.Configuration.Configuration config =
					ConfigurationManager.OpenExeConfiguration (userLevel);
				KeyValueConfigurationElement value = config.AppSettings.Settings [key];
				return value != null ? value.Value : null;
			}

			public string GetSettingValue (string key)
			{
				return ConfigurationManager.AppSettings [key];
			}
		}
		
		class TestContextSection : ConfigurationSection {
			public void TestContext (string label)
			{
				Assert.That (EvaluationContext != null, label);
			}
		}


		[Test]
		public void TestConnectionStringRetrieval ()
		{
			var connStringObj = ConfigurationManager.ConnectionStrings ["test-connstring"];
			Assert.IsNotNull (connStringObj);
			var connString = connStringObj.ConnectionString;
			Assert.IsFalse (String.IsNullOrEmpty (connString));
			Assert.AreEqual ("Server=(local);Initial Catalog=someDb;User Id=someUser;Password=PLACEHOLDER;Application Name=someAppName;Min Pool Size=5;Max Pool Size=500;Connect Timeout=10;Connection Lifetime=29;",
			                 connString);
		}

		[Test]
		public void BadConfig ()
		{
			string xml = @" badXml";

			var file = Path.Combine (tempFolder, "badConfig.config");
			File.WriteAllText (file, xml);

			try {
				var fileMap = new ConfigurationFileMap (file);
				var configuration = ConfigurationManager.OpenMappedMachineConfiguration (fileMap);
				Assert.Fail ("Exception ConfigurationErrorsException was expected.");
			} catch (ConfigurationErrorsException e) {
				Assert.AreEqual (file, e.Filename);
			}

		}
	}
}
