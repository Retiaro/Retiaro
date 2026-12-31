// Authors:
//      Marek Habersack <mhabersack@novell.com>
//
// Copyright (C) 2010 Novell Inc. http://novell.com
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
using System.IO;
using System.Threading;
using System.Web;
using System.Web.Caching;
using System.Web.Hosting;

using NUnit.Framework;

namespace MonoTests.System.Web
{
	[TestFixture]
	public class HttpApplicationTest
	{
		[Test]
		public void GetOutputCacheProviderName ()
		{
			var app = new HttpApplication ();

			Assert.AreEqual ("AspNetInternalProvider", app.GetOutputCacheProviderName (null), "#A1");
		}

		public class FirstModule : IHttpModule
		{
			public static string Seen;

			public void Init (HttpApplication app)
			{
				Seen = (app.Modules ["First"] == this) + " " + (app.Modules ["Second"] is SecondModule) + " " + (HttpContext.Current.ApplicationInstance == app);
			}

			public void Dispose ()
			{
			}
		}

		public class SecondModule : IHttpModule
		{
			public void Init (HttpApplication app)
			{
			}

			public void Dispose ()
			{
			}
		}

		public class ModulesHandler : IHttpHandler
		{
			public bool IsReusable {
				get { return false; }
			}

			public void ProcessRequest (HttpContext context)
			{
				var modules = context.ApplicationInstance.Modules;
				context.Response.Write (FirstModule.Seen + " " + (modules ["First"] is FirstModule) + " " + (modules ["Second"] is SecondModule));
			}
		}

		public class ModulesHost : MarshalByRefObject
		{
			public string Request (string page)
			{
				var output = new StringWriter ();
				HttpRuntime.ProcessRequest (page == null ? new SimpleWorkerRequest ("page", String.Empty, output) : new CookieRequest (page, output));
				return output.ToString ();
			}

			public override object InitializeLifetimeService ()
			{
				return null;
			}
		}

		class CookieRequest : SimpleWorkerRequest
		{
			readonly TextWriter output;

			public CookieRequest (string page, TextWriter output) : base (page, String.Empty, output)
			{
				this.output = output;
			}

			public override void SendStatus (int statusCode, string statusDescription)
			{
				output.Write (statusCode);
			}

			public override void SendKnownResponseHeader (int index, string value)
			{
				if (index == HeaderSetCookie)
					output.Write (" " + value);
			}

			public override void SendResponseFromMemory (byte[] data, int length)
			{
			}
		}

		public class CookiesHandler : IHttpHandler
		{
			public bool IsReusable {
				get { return false; }
			}

			public void ProcessRequest (HttpContext context)
			{
				context.Response.Cookies.Add (new HttpCookie ("A", "1"));
				if (context.Request.Path == "/redirect")
					context.Response.Redirect ("/other", false);
				else
					throw new ApplicationException ("test");
			}
		}

		static string RequestPage (string config, string page)
		{
			string directory = Path.Combine (Path.GetTempPath (), "HttpApplicationTest-" + Guid.NewGuid ().ToString ("N"));
			string bin = Path.Combine (directory, "bin");
			Directory.CreateDirectory (bin);
			foreach (var type in new [] { typeof (HttpApplicationTest), typeof (TestAttribute) }) {
				string assembly = type.Assembly.Location;
				File.Copy (assembly, Path.Combine (bin, Path.GetFileName (assembly)));
			}
			File.WriteAllText (Path.Combine (directory, "web.config"), "<configuration><system.web>" + config + "</system.web></configuration>");

			string result = null;
			var thread = new Thread (() => {
				try {
					var host = (ModulesHost) ApplicationHost.CreateApplicationHost (typeof (ModulesHost), "/", directory);
					result = host.Request (page);
				} catch (Exception e) {
					result = e.ToString ();
				}
			});
			using (ExecutionContext.SuppressFlow ())
				thread.Start ();
			thread.Join ();
			return result;
		}

		static string GetTypeName (Type type)
		{
			return type.FullName + ", " + type.Assembly.GetName ().Name;
		}

		[Test]
		public void Modules_DuringInit ()
		{
			string result = RequestPage ("<httpModules><add name='First' type='" + GetTypeName (typeof (FirstModule)) + "'/>"
				+ "<add name='Second' type='" + GetTypeName (typeof (SecondModule)) + "'/></httpModules>"
				+ "<httpHandlers><clear/><add verb='*' path='*' type='" + GetTypeName (typeof (ModulesHandler)) + "'/></httpHandlers>", null);
			Assert.AreEqual ("True True True True True", result);
		}

		[Test]
		public void Cookies_AfterError ()
		{
			string handlers = "<httpHandlers><clear/><add verb='*' path='*' type='" + GetTypeName (typeof (CookiesHandler)) + "'/></httpHandlers>";
			Assert.AreEqual ("500", RequestPage (handlers, "error"), "#1");
			Assert.AreEqual ("302 A=1; path=/", RequestPage (handlers, "redirect"), "#2");
			Assert.AreEqual ("302 A=1; path=/", RequestPage (handlers + "<customErrors mode='On' defaultRedirect='/other'/>", "error"), "#3");
		}
	}
}
