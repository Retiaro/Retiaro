//
// Unit tests for WSFederationAuthenticationModule and SessionAuthenticationModule
//

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IdentityModel.Services;
using System.IdentityModel.Tokens;
using System.IO;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Web;
using System.Web.Hosting;
using NUnit.Framework;

namespace MonoTests.System.IdentityModel.Services
{
	public class TestToken : SecurityToken
	{
		readonly DateTime validFrom = DateTime.UtcNow;

		public override string Id {
			get { return "test"; }
		}

		public override ReadOnlyCollection<SecurityKey> SecurityKeys {
			get { return new ReadOnlyCollection<SecurityKey> (new SecurityKey [0]); }
		}

		public override DateTime ValidFrom {
			get { return validFrom; }
		}

		public override DateTime ValidTo {
			get { return validFrom.AddHours (1); }
		}
	}

	public class TestTokenHandler : SecurityTokenHandler
	{
		public override Type TokenType {
			get { return typeof (TestToken); }
		}

		public override bool CanValidateToken {
			get { return true; }
		}

		public override string [] GetTokenTypeIdentifiers ()
		{
			return new [] { "urn:test" };
		}

		public override ReadOnlyCollection<ClaimsIdentity> ValidateToken (SecurityToken token)
		{
			return new ReadOnlyCollection<ClaimsIdentity> (new [] { new ClaimsIdentity (new [] { new Claim (ClaimTypes.Name, "Lea") }, "test") });
		}
	}

	public class TestFederationModule : WSFederationAuthenticationModule
	{
		public override SecurityToken GetSecurityToken (HttpRequestBase request)
		{
			return new TestToken ();
		}

		static bool HasOption (string option)
		{
			return (HttpContext.Current.Request.Form ["wctx"] ?? String.Empty).Contains (option);
		}

		protected override void OnSessionSecurityTokenCreated (SessionSecurityTokenCreatedEventArgs args)
		{
			args.SessionToken.IsReferenceMode = HasOption ("reference=1");
			base.OnSessionSecurityTokenCreated (args);
		}

		protected override void OnSignedIn (EventArgs args)
		{
			base.OnSignedIn (args);
			if (HasOption ("leave=1"))
				SignOut (true);
		}
	}

	public class UserHandler : IHttpHandler
	{
		public bool IsReusable {
			get { return false; }
		}

		public void ProcessRequest (HttpContext context)
		{
			if (context.Request.Path == "/secret" && !context.User.Identity.IsAuthenticated)
				context.Response.StatusCode = 401;
			else if (context.Request.Path == "/out")
				FederatedAuthentication.WSFederationAuthenticationModule.SignOut (true);
			context.Response.Write ("user=" + context.User.Identity.Name);
		}
	}

	[Serializable]
	public class SiteResponse
	{
		public int Status;
		public string Location;
		public string Body;
		public List<string> SetCookies = new List<string> ();

		public string Cookies {
			get {
				var pairs = new List<string> ();
				foreach (string cookie in SetCookies)
					pairs.Add (cookie.Split (new [] { ';' }) [0]);
				return String.Join ("; ", pairs.ToArray ());
			}
		}
	}

	class SiteRequest : SimpleWorkerRequest
	{
		readonly string path;
		readonly string cookies;
		readonly byte [] form;
		readonly SiteResponse response;

		public SiteRequest (string path, string cookies, string form, SiteResponse response, TextWriter output)
			: base (path.Substring (1), String.Empty, output)
		{
			this.path = path;
			this.cookies = cookies;
			this.form = form == null ? null : Encoding.ASCII.GetBytes (form);
			this.response = response;
		}

		public override string GetHttpVerbName ()
		{
			return form == null ? "GET" : "POST";
		}

		public override string GetKnownRequestHeader (int index)
		{
			switch (index) {
			case HeaderHost:
				return "app.test";
			case HeaderCookie:
				return cookies;
			case HeaderContentType:
				return form == null ? null : "application/x-www-form-urlencoded";
			case HeaderContentLength:
				return form == null ? null : form.Length.ToString ();
			}
			return base.GetKnownRequestHeader (index);
		}

		public override string GetServerName ()
		{
			return "app.test";
		}

		public override byte [] GetPreloadedEntityBody ()
		{
			return form;
		}

		public override bool IsEntireEntityBodyIsPreloaded ()
		{
			return true;
		}

		public override void SendStatus (int statusCode, string statusDescription)
		{
			response.Status = statusCode;
		}

		public override void SendKnownResponseHeader (int index, string value)
		{
			if (index == HeaderLocation)
				response.Location = value;
			else if (index == HeaderSetCookie)
				response.SetCookies.Add (value);
		}
	}

	public class Site : MarshalByRefObject
	{
		public SiteResponse Send (string path, string cookies, string form)
		{
			var response = new SiteResponse ();
			var output = new StringWriter ();
			HttpRuntime.ProcessRequest (new SiteRequest (path, cookies, form, response, output));
			response.Body = output.ToString ();
			return response;
		}

		public override object InitializeLifetimeService ()
		{
			return null;
		}
	}

	[TestFixture]
	public class WSFederationAuthenticationModuleTest
	{
		static Site site;

		static Site CreateSite ()
		{
			string directory = Path.Combine (Path.GetTempPath (), "WSFederationTest-" + Guid.NewGuid ().ToString ("N"));
			string bin = Path.Combine (directory, "bin");
			Directory.CreateDirectory (bin);
			foreach (var type in new [] { typeof (Site), typeof (TestAttribute) }) {
				string location = type.Assembly.Location;
				File.Copy (location, Path.Combine (bin, Path.GetFileName (location)));
			}

			string name = typeof (Site).Assembly.GetName ().Name;
			string services = typeof (FederatedAuthentication).Assembly.FullName;
			string identity = typeof (SecurityTokenHandler).Assembly.FullName;
			File.WriteAllText (Path.Combine (directory, "web.config"), @"<configuration>
  <configSections>
    <section name='system.identityModel' type='System.IdentityModel.Configuration.SystemIdentityModelSection, " + identity + @"' />
    <section name='system.identityModel.services' type='System.IdentityModel.Services.Configuration.SystemIdentityModelServicesSection, " + services + @"' />
  </configSections>
  <system.identityModel>
    <identityConfiguration>
      <securityTokenHandlers>
        <add type='MonoTests.System.IdentityModel.Services.TestTokenHandler, " + name + @"' />
      </securityTokenHandlers>
    </identityConfiguration>
  </system.identityModel>
  <system.identityModel.services>
    <federationConfiguration>
      <cookieHandler requireSsl='false' />
      <wsFederation passiveRedirectEnabled='true' issuer='https://ip.test/ls/' realm='http://rp.test/' />
    </federationConfiguration>
  </system.identityModel.services>
  <system.web>
    <authentication mode='None' />
    <httpModules>
      <add name='SessionAuthentication' type='System.IdentityModel.Services.SessionAuthenticationModule, " + services + @"' />
      <add name='WSFederation' type='MonoTests.System.IdentityModel.Services.TestFederationModule, " + name + @"' />
    </httpModules>
    <httpHandlers>
      <clear />
      <add verb='*' path='*' type='MonoTests.System.IdentityModel.Services.UserHandler, " + name + @"' />
    </httpHandlers>
  </system.web>
</configuration>");
			return (Site) ApplicationHost.CreateApplicationHost (typeof (Site), "/", directory);
		}

		static SiteResponse Send (string path, string cookies, string form)
		{
			SiteResponse response = null;
			Exception error = null;
			var thread = new Thread (() => {
				try {
					if (site == null)
						site = CreateSite ();
					response = site.Send (path, cookies, form);
				} catch (Exception e) {
					error = e;
				}
			});
			using (ExecutionContext.SuppressFlow ())
				thread.Start ();
			thread.Join ();
			Assert.IsNull (error, "The request failed: " + error);
			return response;
		}

		static SiteResponse SignIn (string context)
		{
			return Send ("/", null, "wa=wsignin1.0&wresult=token&wctx=" + HttpUtility.UrlEncode (context));
		}

		[Test]
		public void Unauthorized_Redirects ()
		{
			var response = Send ("/secret", null, null);
			Assert.AreEqual (302, response.Status, "#1: " + response.Body);
			Assert.IsTrue (response.Location.StartsWith ("https://ip.test/ls/?wa=wsignin1.0&wtrealm=http%3a%2f%2frp.test%2f&wctx=rm%3d0%26id%3dpassive%26ru%3d%252fsecret", StringComparison.Ordinal), "#2: " + response.Location);
		}

		[Test]
		public void SignIn_Session ()
		{
			var response = SignIn ("rm=0&id=passive&ru=/secret");
			Assert.AreEqual (302, response.Status, "#1: " + response.Body);
			Assert.AreEqual ("/secret", response.Location, "#2");
			Assert.IsTrue (response.Cookies.StartsWith ("FedAuth=", StringComparison.Ordinal), "#3");

			var page = Send ("/secret", response.Cookies, null);
			Assert.AreEqual (200, page.Status, "#4");
			Assert.AreEqual ("user=Lea", page.Body, "#5");

			var end = Send ("/out", response.Cookies, null);
			Assert.AreEqual (response.SetCookies.Count, end.SetCookies.Count, "#6");
			Assert.IsTrue (end.SetCookies [0].StartsWith ("FedAuth=;", StringComparison.Ordinal), "#7: " + end.SetCookies [0]);
		}

		[Test]
		public void SignIn_NoReturnUrl ()
		{
			var response = SignIn ("rm=0&id=passive");
			Assert.AreEqual (200, response.Status, "#1: " + response.Body);
			Assert.AreEqual ("user=Lea", response.Body, "#2");
		}

		[Test]
		public void SignIn_OtherSite ()
		{
			foreach (string url in new [] { "http://other.test/", "//other.test/", "https://app.test@other.test/", "https://app.test.other.test/", "javascript:alert(1)" }) {
				var response = SignIn ("rm=0&id=passive&ru=" + HttpUtility.UrlEncode (url));
				Assert.AreEqual (500, response.Status, url);
				Assert.IsNull (response.Location, url);
				Assert.AreEqual (0, response.SetCookies.Count, url);
			}
		}

		[Test]
		[Category ("NotDotNet")]
		public void SignIn_OtherSiteInPath ()
		{
			foreach (string url in new [] { "/\\other.test/", "/\\/other.test/", "/a/..//other.test/" }) {
				var response = SignIn ("rm=0&id=passive&ru=" + HttpUtility.UrlEncode (url));
				Assert.IsNull (response.Location, url);
				Assert.AreEqual (500, response.Status, url);
			}
		}

		[Test]
		public void SignIn_SignOut ()
		{
			var response = SignIn ("ru=/secret&leave=1");
			Assert.AreEqual (302, response.Status, "#1: " + response.Body);
			Assert.IsTrue (response.SetCookies.Count > 0, "#2");
			foreach (string cookie in response.SetCookies)
				Assert.IsTrue (cookie.Contains ("=;"), "#3: " + cookie);
		}

		[Test]
		public void Session_Reference ()
		{
			string cookies = SignIn ("ru=/secret&reference=1").Cookies;
			Assert.AreEqual ("user=Lea", Send ("/secret", cookies, null).Body, "#1");
			Send ("/out", cookies, null);
			Assert.AreEqual (500, Send ("/secret", cookies, null).Status, "#2");
		}

		[Test]
		public void Session_ModifiedCookie ()
		{
			string cookies = SignIn ("rm=0&id=passive").Cookies;
			int middle = cookies.Length / 4;
			string modified = cookies.Substring (0, middle) + (cookies [middle] == 'A' ? 'B' : 'A') + cookies.Substring (middle + 1);
			Assert.AreEqual (500, Send ("/secret", modified, null).Status);
		}
	}
}
