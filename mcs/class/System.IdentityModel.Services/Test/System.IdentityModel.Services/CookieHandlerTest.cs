using System;
using System.IdentityModel.Services;
using System.IO;
using System.Web;
using NUnit.Framework;

namespace MonoTests.System.IdentityModel.Services
{
	[TestFixture]
	public class CookieHandlerTest
	{
		static HttpContext CreateContext ()
		{
			return new HttpContext (new HttpRequest ("a", "http://rp.test/", ""), new HttpResponse (new StringWriter ()));
		}

		[Test]
		public void Write_Chunks ()
		{
			var context = CreateContext ();
			var handler = new ChunkedCookieHandler (1000);
			handler.Write (new byte [1501], "F", "/p", "rp.test", DateTime.UtcNow.AddHours (1), true, true, context);
			var cookies = context.Response.Cookies;
			Assert.AreEqual (3, cookies.Count, "#1");
			Assert.AreEqual (1000, cookies ["F"].Value.Length, "#2");
			Assert.AreEqual (1000, cookies ["F1"].Value.Length, "#3");
			Assert.AreEqual ("AA==", cookies ["F2"].Value, "#4");
			Assert.AreEqual ("/p", cookies ["F2"].Path, "#5");
			Assert.AreEqual ("rp.test", cookies ["F2"].Domain, "#6");
			Assert.IsTrue (cookies ["F2"].Secure && cookies ["F2"].HttpOnly, "#7");
		}

		[Test]
		public void Read_Chunks ()
		{
			var context = CreateContext ();
			var handler = new ChunkedCookieHandler ();
			Assert.IsNull (handler.Read ("F", context), "#1");
			context.Request.Cookies.Set (new HttpCookie ("F", "AQ"));
			context.Request.Cookies.Set (new HttpCookie ("F1", "ID"));
			context.Request.Cookies.Set (new HttpCookie ("F3", "AAAA"));
			var value = handler.Read ("F", context);
			Assert.AreEqual ("01-02-03", BitConverter.ToString (value), "#2");
		}

		[Test]
		public void Delete_Expires ()
		{
			var context = CreateContext ();
			context.Request.Cookies.Set (new HttpCookie ("F", "AQID"));
			new ChunkedCookieHandler ().Delete ("F", "/", null, context);
			Assert.IsTrue (context.Response.Cookies ["F"].Expires < DateTime.UtcNow.AddHours (-1));
		}

		[Test]
		public void ChunkSize_Minimum ()
		{
			Assert.Throws<ArgumentOutOfRangeException> (() => new ChunkedCookieHandler (999));
		}

		[Test]
		public void MatchCookiePath ()
		{
			var handler = new ChunkedCookieHandler { Path = "/app", Domain = "a.test" };
			var root = new Uri ("http://a.test/app");
			Assert.AreEqual ("http://a.test/app/x", handler.MatchCookiePath (root, new Uri ("http://a.test/APP/x")), "#1");
			Assert.AreEqual ("http://s.a.test/app/x", handler.MatchCookiePath (root, new Uri ("http://s.a.test/APP/x")), "#2");
			Assert.AreEqual ("http://xa.test/APP/x", handler.MatchCookiePath (root, new Uri ("http://xa.test/APP/x")), "#3");
			Assert.AreEqual ("http://a.test/other", handler.MatchCookiePath (root, new Uri ("http://a.test/other")), "#4");
		}
	}
}
