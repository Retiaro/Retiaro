using System;
using System.Collections.Specialized;
using System.IdentityModel.Services;
using NUnit.Framework;

namespace MonoTests.System.IdentityModel.Services
{
	[TestFixture]
	public class WSFederationMessageTest
	{
		static readonly Uri baseUrl = new Uri ("https://ip.test/ls/");

		[Test]
		public void CreateFromUri_Types ()
		{
			Assert.IsTrue (WSFederationMessage.CreateFromUri (new Uri ("https://ip.test/ls/?wa=wsignin1.0&wtrealm=urn%3ar")) is SignInRequestMessage, "#1");
			Assert.IsTrue (WSFederationMessage.CreateFromUri (new Uri ("https://ip.test/ls/?wa=wsignin1.0&wresult=x")) is SignInResponseMessage, "#2");
			Assert.IsTrue (WSFederationMessage.CreateFromUri (new Uri ("https://ip.test/ls/?wa=wsignout1.0")) is SignOutRequestMessage, "#3");
			Assert.IsTrue (WSFederationMessage.CreateFromUri (new Uri ("https://ip.test/ls/?wa=wsignoutcleanup1.0")) is SignOutCleanupRequestMessage, "#4");
			Assert.IsTrue (WSFederationMessage.CreateFromUri (new Uri ("https://ip.test/ls/?wa=wattr1.0")) is AttributeRequestMessage, "#5");
			Assert.IsTrue (WSFederationMessage.CreateFromUri (new Uri ("https://ip.test/ls/?wa=wpseudo1.0")) is PseudonymRequestMessage, "#6");
		}

		[Test]
		public void CreateFromUri_NoMessage ()
		{
			WSFederationMessage message;
			Assert.IsFalse (WSFederationMessage.TryCreateFromUri (new Uri ("https://ip.test/ls/?a=1"), out message), "#1");
			Assert.IsNull (message, "#2");
			Assert.Throws<WSFederationMessageException> (() => WSFederationMessage.CreateFromUri (new Uri ("https://ip.test/ls/?a=1")), "#3");
			Assert.Throws<WSFederationMessageException> (() => WSFederationMessage.CreateFromUri (new Uri ("https://ip.test/ls/?wa=other")), "#4");
		}

		[Test]
		public void CreateFromUri_EmptyValue ()
		{
			var message = WSFederationMessage.CreateFromUri (new Uri ("https://ip.test/ls/?wa=wsignout1.0&x="));
			Assert.AreEqual (1, message.Parameters.Count);
		}

		[Test]
		public void CreateFromNameValueCollection_TwoResults ()
		{
			var values = new NameValueCollection { { "wa", "wsignin1.0" }, { "wresult", "x" }, { "wresultptr", "https://ip.test/r" } };
			Assert.Throws<WSFederationMessageException> (() => WSFederationMessage.CreateFromNameValueCollection (baseUrl, values));
		}

		[Test]
		public void SignInRequest_Url ()
		{
			var message = new SignInRequestMessage (baseUrl, "http://rp.test/") { Context = "a=1&b", Freshness = "5" };
			Assert.AreEqual ("https://ip.test/ls/?wa=wsignin1.0&wtrealm=http%3a%2f%2frp.test%2f&wctx=a%3d1%26b&wfresh=5", message.RequestUrl);
		}

		[Test]
		public void SignInRequest_NoRealm ()
		{
			Assert.Throws<WSFederationMessageException> (() => new SignInRequestMessage (baseUrl, null), "#1");
			var message = new SignInRequestMessage (baseUrl, "http://rp.test/") { Realm = null };
			Assert.Throws<WSFederationMessageException> (() => message.RequestUrl.ToString (), "#2");
		}

		[Test]
		public void SignInRequest_Properties ()
		{
			var message = new SignInRequestMessage (baseUrl, "http://rp.test/");
			Assert.Throws<ArgumentException> (() => message.Freshness = "x", "#1");
			Assert.Throws<ArgumentException> (() => message.CurrentTime = "2012-01-02", "#2");
			Assert.Throws<ArgumentException> (() => message.Reply = "not a uri", "#3");
			message.CurrentTime = "2012-01-02T03:04:05Z";
			message.CurrentTime = "";
			Assert.IsNull (message.CurrentTime, "#4");
			Assert.IsFalse (message.Parameters.ContainsKey ("wct"), "#5");
		}

		[Test]
		public void SignInResponse_FormPost ()
		{
			string form = new SignInResponseMessage (new Uri ("https://rp.test/?a=1&b=2"), "<r a=\"'\"/>").WriteFormPost ();
			Assert.IsTrue (form.Contains ("action=\"https://rp.test/?a=1&amp;b=2\""), "#1");
			Assert.IsTrue (form.Contains ("name=\"wresult\" value=\"&lt;r a=&quot;&#39;&quot;/>\"") || form.Contains ("name=\"wresult\" value=\"&lt;r a=&quot;&#39;&quot;/&gt;\""), "#2");
		}

		[Test]
		public void PassiveSignOutUrl ()
		{
			Assert.AreEqual ("https://ip.test/ls/?wa=wsignout1.0&wreply=https%3a%2f%2frp.test%2f&z=3",
				WSFederationAuthenticationModule.GetFederationPassiveSignOutUrl ("https://ip.test/ls/", "https://rp.test/", "z=3"));
		}

		[Test]
		public void CreateSignInRequest_Context ()
		{
			var module = new WSFederationAuthenticationModule { Issuer = "https://ip.test/ls/", Realm = "http://rp.test/", SignInContext = "c" };
			var message = module.CreateSignInRequest ("id", "/a?b=c", true);
			Assert.AreEqual ("rm=1&id=id&cx=c&ru=%2fa%3fb%3dc", message.Context);
		}

		[Test]
		public void VerifyProperties_Https ()
		{
			var module = new WSFederationAuthenticationModule { Issuer = "http://ip.test/ls/", Realm = "http://rp.test/" };
			module.VerifyProperties ();
			module.RequireHttps = true;
			Assert.Throws<InvalidOperationException> (() => module.VerifyProperties ());
		}
	}
}
