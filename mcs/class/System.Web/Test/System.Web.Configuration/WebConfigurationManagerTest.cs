//
// WebConfigurationManagerTest.cs 
//	- unit tests for System.Web.Configuration.WebConfigurationManager
//
// Author:
//	Chris Toshok  <toshok@ximian.com>
//
// Copyright (C) 2005 Novell, Inc (http://www.novell.com)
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


using NUnit.Framework;

using System;
using System.Configuration;
using _Configuration = System.Configuration.Configuration;
using System.IO;
using System.Threading;
using System.Text;
using System.Runtime.InteropServices;
using System.Web.Configuration;
using System.Web.Hosting;
using System.Web;
using System.Web.Security;
using MonoTests.SystemWeb.Framework;
using System.Web.UI;

namespace MonoTests.System.Web.Configuration {

	[TestFixture]
	public class WebConfigurationManagerTest  {

		[TestFixtureTearDown]
		public void Unload ()
		{
			WebTest.Unload ();
		}

		[SetUp]
		public void TestSetUp ()
		{
			WebTest.CopyResource (GetType (), "CustomSectionEmptyCollection.aspx", "CustomSectionEmptyCollection.aspx");
		}
		
		[Test]
		[Category ("NotWorking")]
		public void OpenMachineConfiguration_1 ()
		{
			_Configuration c1 = WebConfigurationManager.OpenMachineConfiguration ();
			_Configuration c2 = ConfigurationManager.OpenMachineConfiguration ();

			Assert.AreEqual (c1.FilePath, c2.FilePath, "A1");
		}

		[Test]
		[Category ("NotWorking")]
		public void OpenMachineConfiguration_2 ()
		{
			_Configuration c1 = WebConfigurationManager.OpenMachineConfiguration ("configTest");
			_Configuration c2 = ConfigurationManager.OpenMachineConfiguration ();

			Assert.AreEqual (c1.FilePath, c2.FilePath, "A1");
		}

		[Test]
		[Category ("NotWorking")]
		public void OpenMachineConfiguration_serverNull ()
		{
			_Configuration c1 = WebConfigurationManager.OpenMachineConfiguration ("configTest", null);
			_Configuration c2 = ConfigurationManager.OpenMachineConfiguration ();

			Assert.AreEqual (c1.FilePath, c2.FilePath, "A1");
		}

		[Test]
		[Category ("NotWorking")]
		public void OpenWebConfiguration_null ()
		{
			_Configuration web = WebConfigurationManager.OpenWebConfiguration (null);
			_Configuration machine = ConfigurationManager.OpenMachineConfiguration ();

			Assert.AreEqual ("web.config", Path.GetFileName (web.FilePath), "A1");
			Assert.AreEqual (Path.GetDirectoryName (web.FilePath), Path.GetDirectoryName (machine.FilePath), "A2");
		}

		[Test]
		[Category ("NotWorking")]
		public void OpenWebConfiguration_empty ()
		{
			_Configuration web1 = WebConfigurationManager.OpenWebConfiguration (null);
			_Configuration web2 = WebConfigurationManager.OpenWebConfiguration ("");
			_Configuration machine = ConfigurationManager.OpenMachineConfiguration ();

			Assert.AreEqual (web1.FilePath, web2.FilePath, "A1");
			Assert.AreEqual (Path.GetDirectoryName (web2.FilePath), Path.GetDirectoryName (machine.FilePath), "A2");
		}

		[Test]
		[Category ("NotWorking")]
		public void OpenWebConfiguration_siteNull ()
		{
			_Configuration web = WebConfigurationManager.OpenWebConfiguration ("", null);
			_Configuration machine = ConfigurationManager.OpenMachineConfiguration ();

			Assert.AreEqual ("web.config", Path.GetFileName (web.FilePath), "A1");
			Assert.AreEqual (Path.GetDirectoryName (web.FilePath), Path.GetDirectoryName (machine.FilePath), "A2");
		}

		[Test]
		[Category ("NotWorking")]
		[ExpectedException (typeof (ConfigurationErrorsException))]
		public void OpenWebConfiguration_siteNull2_absolutePath ()
		{
			WebConfigurationManager.OpenWebConfiguration ("", null, "/clientTest");
		}

		[Test]
		[Category ("NotWorking")]
		public void OpenWebConfiguration_siteNull2 ()
		{
			_Configuration web = WebConfigurationManager.OpenWebConfiguration ("", null, "clientTest");
			_Configuration machine = ConfigurationManager.OpenMachineConfiguration ();

			Assert.AreEqual ("web.config", Path.GetFileName (web.FilePath), "A1");
			Assert.AreEqual (Path.GetDirectoryName (web.FilePath), Path.GetDirectoryName (machine.FilePath), "A2");
		}

		[Test]
		[Category ("NotWorking")]
		public void GetWebApplicationSection_1 ()
		{
			Assert.IsNotNull (WebConfigurationManager.GetWebApplicationSection ("system.web/clientTarget"), "A1");
		}

		[Test]
		[Category ("NotWorking")]
		public void GetSection_1 ()
		{
			object sect1 = WebConfigurationManager.GetSection ("system.web/clientTarget");
			object sect2 = WebConfigurationManager.GetSection ("system.web/clientTarget");
			Assert.AreEqual (sect1, sect2, "A1");

			sect1 = WebConfigurationManager.GetSection ("foo");
			Assert.IsNull (sect1);

			sect1 = WebConfigurationManager.GetSection ("appSettings");
			Assert.IsNotNull (sect1, "A2");

			sect1 = WebConfigurationManager.GetSection ("connectionStrings");
			Assert.IsNotNull (sect1, "A3");
		}

		[Test]
		[Category ("NotWorking")]
		[ExpectedException (typeof (InvalidOperationException))]
		// InvalidOperationException (WebConfigurationManager.GetSection(sectionName,path) can only be called from within a web application.)
		// thrown from WebConfigurationManager.GetSection
		public void GetSection_2 ()
		{
			object sect1 = WebConfigurationManager.GetSection ("system.web/clientTarget", "/clientTest");
			Assert.IsNull (sect1, "A1");
		}

		[Test]
		[Category ("NunitWeb")]
		public void ClientTarget () {
			new WebTest (PageInvoker.CreateOnLoad (ClientTarget_load)).Run ();
		}

		public static void ClientTarget_load (Page p) {
			ClientTargetSection sec = (ClientTargetSection) WebConfigurationManager.GetSection ("system.web/clientTarget");
			ClientTarget clientTarget = sec.ClientTargets ["downlevel"];
			if (clientTarget == null)
				Assert.Fail ("ClientTarget Section: downlevel");
		}

		[Test]
		[Category ("NotWorking")]
		public void OpenMappedMachineConfiguration ()
		{
			ConfigurationFileMap map = new ConfigurationFileMap ();

			_Configuration c1 = WebConfigurationManager.OpenMappedMachineConfiguration (map, "clientTest");
			_Configuration c2 = ConfigurationManager.OpenMappedMachineConfiguration (map);

			Assert.AreEqual (c1.FilePath, c2.FilePath, "A1");
		}

		[Test]
		[Category ("NotWorking")]
		[ExpectedException (typeof (ConfigurationErrorsException))]
		// same stack trace for OpenWebConfiguration_siteNull2_absolutePath.
		public void OpenMappedMachineConfiguration_absolute ()
		{
			ConfigurationFileMap map = new ConfigurationFileMap ();

			WebConfigurationManager.OpenMappedMachineConfiguration (map, "/clientTest");
		}

		[Test]
		public void StaticProps ()
		{
			Assert.IsNotNull (WebConfigurationManager.AppSettings, "A1");
			Assert.IsNotNull (WebConfigurationManager.ConnectionStrings, "A2");
		}

		[Test]
		public void CustomSectionEmptyCollection ()
		{
			WebTest t = new WebTest ("CustomSectionEmptyCollection.aspx");
			t.Run ();
		}

		[Test]
		public void HostedPaths ()
		{
			new WebTest (PageInvoker.CreateOnLoad (CheckHostedPaths)).Run ();
		}

		public static void CheckHostedPaths (Page page)
		{
			object section = WebConfigurationManager.GetSection ("system.web/authorization", HttpRuntime.AppDomainAppVirtualPath);
			foreach (string path in new string [] { "~", "~/", "/", "/other" })
				Assert.AreSame (section, WebConfigurationManager.GetSection ("system.web/authorization", path), path);

			string file = Path.Combine (HttpRuntime.AppDomainAppPath, "web.config");
			Assert.IsTrue (String.Equals (file, WebConfigurationManager.OpenWebConfiguration ("~/").FilePath, StringComparison.OrdinalIgnoreCase), "open ~/");
		}

		public class LocationHost : MarshalByRefObject
		{
			public string FirstRule (string path)
			{
				return ((AuthorizationSection) WebConfigurationManager.GetSection ("system.web/authorization", path)).Rules [0].Action.ToString ();
			}

			public void Stop ()
			{
				HttpRuntime.UnloadAppDomain ();
			}
		}

		[Test]
		public void HostedLocation ()
		{
			const string deny = "<system.web><authorization><deny users=\"*\"/></authorization></system.web>";
			string directory = Path.Combine (Path.GetTempPath (), Guid.NewGuid ().ToString ("N"));
			string bin = Path.Combine (directory, "bin");
			Directory.CreateDirectory (bin);
			Directory.CreateDirectory (Path.Combine (directory, "secret"));
			Directory.CreateDirectory (Path.Combine (directory, "open", "folder", "secret"));
			foreach (string file in Directory.GetFiles (Path.GetDirectoryName (typeof (LocationHost).Assembly.Location), "*.dll"))
				File.Copy (file, Path.Combine (bin, Path.GetFileName (file)));
			File.WriteAllText (Path.Combine (directory, "web.config"), "<configuration><location path=\"admin\">" + deny + "</location><location path=\"one.aspx\">" + deny + "</location></configuration>");
			File.WriteAllText (Path.Combine (directory, "secret", "web.config"), "<configuration>" + deny + "</configuration>");
			File.WriteAllText (Path.Combine (directory, "open", "folder", "secret", "web.config"), "<configuration>" + deny + "</configuration>");

			var host = (LocationHost) ApplicationHost.CreateApplicationHost (typeof (LocationHost), "/app", directory);
			try {
				foreach (string path in new string [] { "/app/admin", "/app/admin/a.aspx", "/app/ADMIN/a.aspx", "/APP/Admin/sub/a.aspx", "/app//admin/a.aspx", "/app/./admin/a.aspx", "/app/other/../admin/a.aspx", "/app/admin\\a.aspx", "/app/one.aspx", "/app/secret/a.aspx", "/app/./secret/a.aspx", "/app/open/folder/secret/a.aspx", "/app/Open/Folder/Secret/sub/a.aspx" })
					Assert.AreEqual ("Deny", host.FirstRule (path), path);
				foreach (string path in new string [] { "/app", "/app/a.aspx", "/app/administrator/a.aspx", "/app/admin/../a.aspx", "/app/open/a.aspx", "/app/open/folder/a.aspx", "/app/.." })
					Assert.AreEqual ("Allow", host.FirstRule (path), path);
				Assert.Throws<HttpException> (() => host.FirstRule ("/app/../../a.aspx"));
			} finally {
				host.Stop ();
			}
		}

		const string Session = "/app/(aaaaaaaaaaaaaaaaaaaaaaaa)/";

		class StatusRequest : SimpleWorkerRequest
		{
			readonly string path;
			readonly string pathInfo;
			public int Status;
			public readonly ManualResetEvent Done = new ManualResetEvent (false);

			public StatusRequest (string path, string pathInfo, string query)
				: base ("a", query, new StringWriter ())
			{
				this.path = path;
				this.pathInfo = pathInfo;
			}

			public override string GetUriPath () { return path + pathInfo; }
			public override string GetFilePath () { return path; }
			public override string GetRawUrl () { return path + pathInfo; }
			public override string GetPathInfo () { return pathInfo; }
			public override string MapPath (string path) { return base.MapPath (path.Replace ("/app/linked", "/app/v1.2")); }
			public override void SendStatus (int statusCode, string statusDescription) { Status = statusCode; }
			public override void EndOfRequest () { Done.Set (); }
		}

		public class AnyHandler : IHttpHandler
		{
			public bool IsReusable {
				get { return true; }
			}

			public void ProcessRequest (HttpContext context)
			{
				string path = context.Request.QueryString ["rewrite"];
				if (path != null)
					context.RewritePath (path);
				path = context.Request.QueryString ["execute"];
				if (path != null)
					context.Server.Execute (path);
			}
		}

		public class StatusHost : MarshalByRefObject
		{
			public int GetStatus (string path, string query = "", string pathInfo = "")
			{
				var request = new StatusRequest (path, pathInfo, query);
				HttpRuntime.ProcessRequest (request);
				Assert.IsTrue (request.Done.WaitOne (30000), path);
				return request.Status;
			}

			public int GetSectionStatus (string path)
			{
				try {
					WebConfigurationManager.GetSection ("system.web/authorization", path);
					return 200;
				} catch (HttpException e) {
					return e.GetHttpCode ();
				}
			}

			public void Stop ()
			{
				HttpRuntime.UnloadAppDomain ();
			}
		}

		[DllImport ("kernel32.dll", CharSet = CharSet.Unicode)]
		static extern int GetShortPathName (string path, StringBuilder shortPath, int size);

		static string GetShortName (string path)
		{
			var buffer = new StringBuilder (1000);
			GetShortPathName (path, buffer, buffer.Capacity);
			return Path.GetFileName (buffer.ToString ());
		}

		static void CheckOtherNames (bool relaxed, Action<StatusHost, string> check)
		{
			if (Path.DirectorySeparatorChar != '\\')
				Assert.Ignore ("File names have no other form on this system.");

			string directory = Path.Combine (Path.GetTempPath (), Guid.NewGuid ().ToString ("N"));
			string bin = Path.Combine (directory, "bin");
			Directory.CreateDirectory (bin);
			foreach (string file in Directory.GetFiles (Path.GetDirectoryName (typeof (StatusHost).Assembly.Location), "*.dll"))
				File.Copy (file, Path.Combine (bin, Path.GetFileName (file)));
			foreach (string name in new string [] { "admin", "a folder with a long name", "v1.2", "v1.2\\sub", ".net", "a..b", "x~y", "\u00e9t\u00e9" }) {
				Directory.CreateDirectory (Path.Combine (directory, name));
				File.WriteAllText (Path.Combine (directory, name, "a.txt"), "a");
			}
			File.WriteAllText (Path.Combine (directory, "web.config"), "<configuration><system.web><authentication mode=\"None\"/><httpRuntime relaxedUrlToFileSystemMapping=\"" + (relaxed ? "true" : "false")
				+ "\"/><httpHandlers><add verb=\"*\" path=\"*.txt\" type=\"System.Web.StaticFileHandler\"/><add verb=\"*\" path=\"*.any\" type=\"" + typeof (AnyHandler).AssemblyQualifiedName
				+ "\"/></httpHandlers></system.web><location path=\"admin\"><system.web><authorization><deny users=\"*\"/></authorization></system.web></location></configuration>");

			Directory.CreateDirectory (Path.Combine (directory, "errors"));
			File.WriteAllText (Path.Combine (directory, "errors", "web.config"), "<configuration><system.web><customErrors mode=\"On\" defaultRedirect=\"~/error.any\"/></system.web></configuration>");

			var host = (StatusHost) ApplicationHost.CreateApplicationHost (typeof (StatusHost), "/app", directory);
			try {
				check (host, directory);
			} finally {
				host.Stop ();
			}
		}

		[TestCase (false)]
		[TestCase (true)]
		public void OtherNamesOfFiles (bool relaxed)
		{
			CheckOtherNames (relaxed, (host, directory) => {
				Assert.AreEqual (401, host.GetStatus ("/app/admin/a.txt"), "denied");
				Assert.AreEqual (401, host.GetStatus (Session + "admin/a.txt"), "session denied");
				foreach (string name in new string [] { "admin.", "admin ", "admin..", "admin. ", "admin .", "admin\u00a0", "admin\u3000", "v1.2/.. /admin" }) {
					Assert.AreEqual (404, host.GetStatus ("/app/" + name + "/a.txt"), "file " + name);
					Assert.AreEqual (404, host.GetStatus ("/app/" + name + "/b.any"), "handler " + name);
					Assert.AreEqual (404, host.GetSectionStatus ("/app/" + name + "/a.txt"), "section " + name);
					Assert.AreEqual (404, host.GetStatus ("/app/a.any", "rewrite=" + Uri.EscapeDataString ("~/" + name + "/b.any")), "rewrite " + name);
					Assert.AreEqual (500, host.GetStatus ("/app/a.any", "execute=" + Uri.EscapeDataString ("~/" + name + "/b.any")), "execute " + name);
					Assert.AreEqual (404, host.GetStatus (Session + name + "/a.txt"), "session " + name);
				}
				Assert.AreEqual (404, host.GetStatus ("/app/web.config."), "web.config.");
				Assert.AreEqual (200, host.GetStatus ("/app/linked/sub/b.any"), "linked folder");
				Assert.AreEqual (404, host.GetStatus ("/app/linked/sub /b.any"), "other name in a linked folder");
				Assert.AreEqual (302, host.GetStatus ("/app/errors/missing.txt"), "settings of the folder");
				foreach (string name in new string [] { "errors.", "errors ", "errors\u00a0" })
					Assert.AreEqual (404, host.GetStatus ("/app/" + name + "/missing.txt"), "settings of " + name);
				Assert.AreEqual (500, host.GetStatus ("/app/admin\t/"), "tab");
				foreach (string space in new string [] { " ", "\u00a0" }) {
					Assert.AreEqual (relaxed ? 403 : 404, host.GetStatus ("/app/web.config" + space), "web.config" + space);
					Assert.AreEqual (relaxed ? 401 : 404, host.GetStatus ("/app/admin/a.txt" + space), "denied" + space);
					Assert.AreEqual (relaxed ? 200 : 404, host.GetStatus ("/app/v1.2/a.txt" + space), "a.txt" + space);
				}
			});
		}

		[Test]
		public void ShortNamesOfFiles ()
		{
			CheckOtherNames (false, (host, directory) => {
				foreach (string name in new string [] { "a folder with a long name", "web.config" }) {
					string shortName = GetShortName (Path.Combine (directory, name));
					if (shortName.Length == 0 || String.Equals (name, shortName, StringComparison.OrdinalIgnoreCase))
						Assert.Ignore ("This volume has no short names.");
					string path = "/app/" + shortName + (name == "web.config" ? "" : "/a.txt");
					Assert.AreEqual (404, host.GetStatus (path), path);
					Assert.AreEqual (404, host.GetStatus (path.Replace ("/app/", Session)), "session " + path);
					Assert.AreEqual (404, host.GetSectionStatus (path), "section " + path);
				}
			});
		}

		[TestCase (false)]
		[TestCase (true)]
		public void AcceptedNamesOfFiles (bool relaxed)
		{
			CheckOtherNames (relaxed, (host, directory) => {
				foreach (string path in new string [] { "a folder with a long name/a.txt", "v1.2/a.txt", ".net/a.txt", "a..b/a.txt", "x~y/a.txt", "\u00e9t\u00e9/a.txt", "admin/../v1.2/a.txt", "virtual~1/b.any", "virtual /b.any" }) {
					Assert.AreEqual (200, host.GetStatus ("/app/" + path), path);
					Assert.AreEqual (200, host.GetStatus (Session + path), "session " + path);
					Assert.AreEqual (200, host.GetSectionStatus ("/app/" + path), "section " + path);
				}
				Assert.AreEqual (relaxed ? 200 : 404, host.GetStatus ("/app/virtual./b.any"), "virtual.");
				Assert.AreEqual (200, host.GetStatus ("/app/a.any", "rewrite=" + Uri.EscapeDataString ("~/v1.2/b.any ")), "rewrite");
			});
		}

		[Test]
		public void AuthorizationIgnoresPathInfo ()
		{
			CheckOtherNames (false, (host, directory) => {
				foreach (string info in new string [] { "", "/x", "/x.", "/../../v1.2/b.any", "/../../a.any" })
					Assert.AreEqual (401, host.GetStatus ("/app/admin/b.any", "", info), "denied " + info);
				foreach (string info in new string [] { "/x", "/x.", "/a./b", "/../admin/b.any" })
					Assert.AreEqual (200, host.GetStatus ("/app/v1.2/b.any", "", info), "allowed " + info);
			});
		}

		static _Configuration OpenMapped (string virtualPath, bool application, string config)
		{
			string directory = Path.Combine (Path.GetTempPath (), Guid.NewGuid ().ToString ("N"));
			Directory.CreateDirectory (Path.Combine (directory, "sub"));
			try {
				File.WriteAllText (Path.Combine (directory, "web.config"), config);
				var map = new WebConfigurationFileMap ();
				map.VirtualDirectories.Add ("/other", new VirtualDirectoryMapping (Path.GetTempPath (), true));
				map.VirtualDirectories.Add ("/app", new VirtualDirectoryMapping (directory, application));
				var mapped = WebConfigurationManager.OpenMappedWebConfiguration (map, virtualPath);
				mapped.GetSection ("system.web/authorization");
				mapped.GetSection ("system.web/authentication");
				return mapped;
			} finally {
				Directory.Delete (directory, true);
			}
		}

		const string MappedConfig = "<configuration><appSettings><add key=\"a\" value=\"b\"/></appSettings><system.web><authentication mode=\"Forms\"/><authorization><deny users=\"?\"/></authorization></system.web></configuration>";

		[TestCase ("/app")]
		[TestCase ("/app/")]
		[TestCase ("/app/sub")]
		public void OpenMappedApplication (string virtualPath)
		{
			_Configuration mapped = OpenMapped (virtualPath, true, MappedConfig);
			Assert.AreEqual ("b", mapped.AppSettings.Settings ["a"].Value, "#1");
			Assert.AreEqual (AuthenticationMode.Forms, ((AuthenticationSection) mapped.GetSection ("system.web/authentication")).Mode, "#2");
			Assert.AreEqual (2, ((AuthorizationSection) mapped.GetSection ("system.web/authorization")).Rules.Count, "#3");
		}

		[Test]
		public void OpenMappedDirectory ()
		{
			var error = Assert.Throws<ConfigurationErrorsException> (() => OpenMapped ("/app", false, MappedConfig));
			Assert.IsTrue (error.Message.Contains ("beyond application level"));
		}

		[TestCase ("/")]
		[TestCase ("/none")]
		public void OpenUnmappedPath (string virtualPath)
		{
			Assert.Throws<ArgumentOutOfRangeException> (() => OpenMapped (virtualPath, true, MappedConfig));
		}
	}
}

