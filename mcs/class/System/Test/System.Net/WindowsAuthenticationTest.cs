//
// WindowsAuthenticationTest.cs - NTLM and Negotiate in System.Net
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
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Authentication.ExtendedProtection;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;

using MonoTests.Helpers;
using NUnit.Framework;

namespace MonoTests.System.Net
{
	[TestFixture]
	public class WindowsAuthenticationTest
	{
		static void WindowsOnly ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("Windows only.");
		}

		[Test]
		public void Modules ()
		{
			WindowsOnly ();
			var names = new List<string> ();
			IEnumerator e = AuthenticationManager.RegisteredModules;
			while (e.MoveNext ())
				names.Add (((IAuthenticationModule) e.Current).AuthenticationType);
			Assert.AreEqual ("Negotiate,Kerberos,NTLM,Digest,Basic", string.Join (",", names));
		}

		[Test]
		public void CustomTargetNames ()
		{
			AuthenticationManager.CustomTargetNameDictionary ["http://a.example/b"] = "HTTP/c";
			try {
				Assert.AreEqual ("HTTP/c", AuthenticationManager.CustomTargetNameDictionary ["http://a.example/b"]);
			} finally {
				AuthenticationManager.CustomTargetNameDictionary.Remove ("http://a.example/b");
			}
		}

		[Test]
		public void ExtendedProtectionPolicyValues ()
		{
			var policy = new ExtendedProtectionPolicy (PolicyEnforcement.Never);
			Assert.AreEqual (PolicyEnforcement.Never, policy.PolicyEnforcement);
			Assert.IsNull (policy.CustomServiceNames);
			policy = new ExtendedProtectionPolicy (PolicyEnforcement.Always, ProtectionScenario.TrustedProxy, new [] { "HTTP/a" });
			Assert.AreEqual (1, policy.CustomServiceNames.Count);
			Assert.Throws<ArgumentException> (() => new ExtendedProtectionPolicy (PolicyEnforcement.Never, ProtectionScenario.TrustedProxy, new [] { "HTTP/a" }));
		}

		static void Streams (Action<NegotiateStream> client, Action<NegotiateStream> server)
		{
			var listener = new TcpListener (IPAddress.Loopback, 0);
			listener.Start ();
			try {
				using (var c = new TcpClient ()) {
					c.Connect ((IPEndPoint) listener.LocalEndpoint);
					using (var s = listener.AcceptTcpClient ()) {
						c.ReceiveTimeout = s.ReceiveTimeout = 20000;
						using (var cs = new NegotiateStream (c.GetStream ()))
						using (var ss = new NegotiateStream (s.GetStream ())) {
							Task t = Task.Run (() => server (ss));
							client (cs);
							Assert.IsTrue (t.Wait (20000), "server");
						}
					}
				}
			} finally {
				listener.Stop ();
			}
		}

		[Test]
		public void NegotiateStreamEncrypts ()
		{
			WindowsOnly ();
			byte [] message = Encoding.UTF8.GetBytes ("hello");
			var received = new byte [message.Length];
			Streams (client => {
				client.AuthenticateAsClient ();
				Assert.IsTrue (client.IsAuthenticated, "client");
				Assert.IsTrue (client.IsEncrypted, "encrypted");
				Assert.IsTrue (client.IsSigned, "signed");
				client.Write (message, 0, message.Length);
			}, server => {
				server.AuthenticateAsServer ();
				Assert.IsTrue (server.IsServer, "IsServer");
				int n = 0;
				while (n < received.Length) {
					int r = server.Read (received, n, received.Length - n);
					Assert.AreNotEqual (0, r, "end");
					n += r;
				}
			});
			Assert.AreEqual (message, received);
		}

		class RecordingStream : MemoryStream
		{
			readonly Stream stream;
			public bool Tamper;
			public readonly MemoryStream Written = new MemoryStream ();

			public RecordingStream (Stream stream)
			{
				this.stream = stream;
			}

			public override int Read (byte [] buffer, int offset, int count)
			{
				return stream.Read (buffer, offset, count);
			}

			public override void Write (byte [] buffer, int offset, int count)
			{
				Written.Write (buffer, offset, count);
				var copy = new byte [count];
				Array.Copy (buffer, offset, copy, 0, count);
				if (Tamper)
					copy [count - 1] ^= 1;
				stream.Write (copy, 0, count);
			}
		}

		[TestCase (ProtectionLevel.EncryptAndSign)]
		[TestCase (ProtectionLevel.Sign)]
		public void NegotiateStreamRefusesAModifiedMessage (ProtectionLevel level)
		{
			WindowsOnly ();
			byte [] message = Encoding.UTF8.GetBytes ("a message to protect");
			var listener = new TcpListener (IPAddress.Loopback, 0);
			listener.Start ();
			try {
				using (var c = new TcpClient ()) {
					c.Connect ((IPEndPoint) listener.LocalEndpoint);
					using (var s = listener.AcceptTcpClient ()) {
						c.ReceiveTimeout = s.ReceiveTimeout = 20000;
						var record = new RecordingStream (c.GetStream ());
						using (var client = new NegotiateStream (record))
						using (var server = new NegotiateStream (s.GetStream ())) {
							Task t = Task.Run (() => server.AuthenticateAsServer (CredentialCache.DefaultNetworkCredentials, level, TokenImpersonationLevel.Identification));
							client.AuthenticateAsClient (CredentialCache.DefaultNetworkCredentials, "", level, TokenImpersonationLevel.Identification);
							Assert.IsTrue (t.Wait (20000), "server");

							record.Written.SetLength (0);
							client.Write (message, 0, message.Length);
							bool clear = Encoding.ASCII.GetString (record.Written.ToArray ()).Contains ("a message to protect");
							Assert.AreEqual (level == ProtectionLevel.Sign, clear, "clear text");
							var received = new byte [message.Length];
							Assert.AreEqual (message.Length, server.Read (received, 0, received.Length));
							Assert.AreEqual (message, received);

							record.Tamper = true;
							client.Write (message, 0, message.Length);
							Assert.Throws<IOException> (() => server.Read (received, 0, received.Length));
						}
					}
				}
			} finally {
				listener.Stop ();
			}
		}

		// The listener keeps the user of a connection, like IIS.
		[Test]
		public void ConnectionIsNotUsedForAnotherUser ()
		{
			WindowsOnly ();
			int port = NetworkHelpers.FindFreePort ();
			string url = "http://localhost:" + port + "/user/";
			using (var listener = new HttpListener ()) {
				listener.Prefixes.Add (url);
				listener.AuthenticationSchemes = AuthenticationSchemes.Ntlm;
				listener.UnsafeConnectionNtlmAuthentication = true;
				listener.Start ();
				Task.Run (() => {
					try {
						while (true) {
							HttpListenerContext context = listener.GetContext ();
							context.Response.StatusCode = int.Parse (context.Request.Url.Segments [2]);
							context.Response.RedirectLocation = url + "200";
							context.Response.Close ();
						}
					} catch (Exception) {
					}
				});

				foreach (int status in new [] { 200, 404, 302 }) {
					Assert.AreEqual (status, Status (url + status, CredentialCache.DefaultCredentials, false), "current user");
					Assert.AreEqual (401, Status (url + "200", null, false), "nobody after " + status);
				}
				Assert.AreEqual (200, Status (url + "200", CredentialCache.DefaultCredentials, true), "shared");
				Assert.AreEqual (401, Status (url + "200", null, false), "nobody after shared");
			}
		}

		static int Status (string url, ICredentials credentials, bool share)
		{
			var request = (HttpWebRequest) WebRequest.Create (url);
			request.Proxy = null;
			request.Credentials = credentials;
			request.UnsafeAuthenticatedConnectionSharing = share;
			request.AllowAutoRedirect = false;
			request.Timeout = 20000;
			try {
				using (var response = (HttpWebResponse) request.GetResponse ())
					return (int) response.StatusCode;
			} catch (WebException e) {
				Assert.IsNotNull (e.Response, e.ToString ());
				using (var response = (HttpWebResponse) e.Response)
					return (int) response.StatusCode;
			}
		}

		[Test]
		public void AuthenticationWithoutKeepAlive ()
		{
			WindowsOnly ();
			string user;
			using (HttpWebResponse response = Get (AuthenticationSchemes.Ntlm, CredentialCache.DefaultCredentials, out user, PolicyEnforcement.Never, false))
				Assert.AreEqual (HttpStatusCode.OK, response.StatusCode);
			Assert.AreEqual (WindowsIdentity.GetCurrent ().Name, user);
		}

		[Test]
		public void NegotiateStreamRefusesAWrongPassword ()
		{
			WindowsOnly ();
			var wrong = new NetworkCredential ("no-such-user-" + Guid.NewGuid ().ToString ("N").Substring (0, 8), "wrong", Environment.MachineName);
			Streams (client => {
				Assert.Throws<InvalidCredentialException> (() => client.AuthenticateAsClient (wrong, ""));
				Assert.IsFalse (client.IsAuthenticated, "client");
			}, server => {
				Assert.Throws<InvalidCredentialException> (() => server.AuthenticateAsServer ());
				Assert.IsFalse (server.IsAuthenticated, "server");
			});
		}

		static HttpWebResponse Get (AuthenticationSchemes schemes, ICredentials credentials, out string user, PolicyEnforcement enforcement = PolicyEnforcement.Never, bool keepAlive = true)
		{
			int port = NetworkHelpers.FindFreePort ();
			string url = "http://localhost:" + port + "/auth/";
			using (var listener = new HttpListener ()) {
				listener.Prefixes.Add (url);
				listener.AuthenticationSchemes = schemes;
				listener.ExtendedProtectionPolicy = new ExtendedProtectionPolicy (enforcement);
				listener.Start ();
				Task<string> server = listener.GetContextAsync ().ContinueWith (t => {
					if (t.IsFaulted || t.IsCanceled)
						return null;
					string name = t.Result.User == null ? null : t.Result.User.Identity.Name;
					t.Result.Response.Close ();
					return name;
				});

				var request = (HttpWebRequest) WebRequest.Create (url);
				request.Credentials = credentials;
				request.KeepAlive = keepAlive;
				request.Timeout = 20000;
				HttpWebResponse response;
				try {
					response = (HttpWebResponse) request.GetResponse ();
					Assert.IsTrue (server.Wait (20000), "server");
					user = server.Result;
				} catch (WebException e) {
					Assert.IsNotNull (e.Response, e.ToString ());
					response = (HttpWebResponse) e.Response;
					Assert.IsFalse (server.IsCompleted, "The listener received a refused request.");
					user = null;
				}
				return response;
			}
		}

		[Test]
		public void HttpListenerChallenges ()
		{
			WindowsOnly ();
			string user;
			using (HttpWebResponse response = Get (AuthenticationSchemes.IntegratedWindowsAuthentication, null, out user)) {
				Assert.AreEqual (HttpStatusCode.Unauthorized, response.StatusCode);
				Assert.AreEqual (new [] { "Negotiate", "NTLM" }, response.Headers.GetValues ("WWW-Authenticate"));
			}
		}

		[Test]
		public void HttpListenerRefusesAWrongPassword ()
		{
			WindowsOnly ();
			var wrong = new NetworkCredential ("no-such-user-" + Guid.NewGuid ().ToString ("N").Substring (0, 8), "wrong", Environment.MachineName);
			foreach (AuthenticationSchemes scheme in new [] { AuthenticationSchemes.Ntlm, AuthenticationSchemes.Negotiate }) {
				string user;
				using (HttpWebResponse response = Get (scheme, wrong, out user))
					Assert.AreEqual (HttpStatusCode.Unauthorized, response.StatusCode, scheme.ToString ());
			}
		}

		[Test]
		public void HttpListenerAuthenticatesTheCurrentUser ()
		{
			WindowsOnly ();
			foreach (AuthenticationSchemes scheme in new [] { AuthenticationSchemes.Ntlm, AuthenticationSchemes.Negotiate }) {
				string user;
				using (HttpWebResponse response = Get (scheme, CredentialCache.DefaultCredentials, out user))
					Assert.AreEqual (HttpStatusCode.OK, response.StatusCode, scheme.ToString ());
				Assert.AreEqual (WindowsIdentity.GetCurrent ().Name, user, scheme.ToString ());
			}
		}

		[Test]
		public void HttpListenerChecksTheServiceName ()
		{
			WindowsOnly ();
			// Windows itself refuses the names of other machines from a local client.
			string local = "HTTP/" + Environment.MachineName;
			const string Other = "HTTP/other.example";
			foreach (AuthenticationSchemes scheme in new [] { AuthenticationSchemes.Ntlm, AuthenticationSchemes.Negotiate }) {
				Assert.AreEqual (HttpStatusCode.OK, GetWithServiceName (scheme, local, local, PolicyEnforcement.Always), scheme + " expected");
				Assert.AreEqual (HttpStatusCode.Unauthorized, GetWithServiceName (scheme, local, Other, PolicyEnforcement.Always), scheme + " other");
				Assert.AreEqual (HttpStatusCode.Unauthorized, GetWithServiceName (scheme, local, Other, PolicyEnforcement.WhenSupported), scheme + " other, when supported");
				Assert.AreEqual (HttpStatusCode.OK, GetWithServiceName (scheme, local, Other, PolicyEnforcement.Never), scheme + " other, never");
			}
		}

		[Test]
		public void HttpListenerThrowsTheErrorOfTheSelector ()
		{
			WindowsOnly ();
			int port = NetworkHelpers.FindFreePort ();
			using (var listener = new HttpListener ()) {
				listener.Prefixes.Add ("http://localhost:" + port + "/");
				listener.AuthenticationSchemes = AuthenticationSchemes.Ntlm;
				listener.ExtendedProtectionSelectorDelegate = r => { throw new ApplicationException ("selector"); };
				listener.Start ();
				Task<HttpListenerContext> server = listener.GetContextAsync ();
				var request = (HttpWebRequest) WebRequest.Create ("http://localhost:" + port + "/");
				request.Timeout = 2000;
				try {
					request.GetResponse ().Close ();
					Assert.Fail ("answered");
				} catch (WebException e) {
					Assert.AreEqual (WebExceptionStatus.Timeout, e.Status, "client");
				}
				try {
					server.Wait (10000);
					Assert.Fail ("accepted");
				} catch (AggregateException e) {
					Assert.AreEqual ("selector", e.InnerException.Message, "server");
				}
			}
		}

		static HttpStatusCode GetWithServiceName (AuthenticationSchemes scheme, string name, string accepted, PolicyEnforcement enforcement)
		{
			int port = NetworkHelpers.FindFreePort ();
			string url = "http://localhost:" + port + "/names/";
			using (var listener = new HttpListener ()) {
				listener.Prefixes.Add (url);
				listener.AuthenticationSchemes = scheme;
				if (enforcement == PolicyEnforcement.Never)
					listener.ExtendedProtectionPolicy = new ExtendedProtectionPolicy (enforcement);
				else
					listener.ExtendedProtectionPolicy = new ExtendedProtectionPolicy (enforcement, ProtectionScenario.TransportSelected,
						new ServiceNameCollection (new [] { accepted }));
				listener.Start ();
				Task server = listener.GetContextAsync ().ContinueWith (t => {
					if (t.Status == TaskStatus.RanToCompletion)
						t.Result.Response.Close ();
				});

				AuthenticationManager.CustomTargetNameDictionary.Add (url, name);
				try {
					var request = (HttpWebRequest) WebRequest.Create (url);
					request.Credentials = CredentialCache.DefaultCredentials;
					request.Timeout = 20000;
					using (var response = (HttpWebResponse) request.GetResponse ())
						return response.StatusCode;
				} catch (WebException e) {
					Assert.IsNotNull (e.Response, e.ToString ());
					using (var response = (HttpWebResponse) e.Response)
						return response.StatusCode;
				} finally {
					AuthenticationManager.CustomTargetNameDictionary.Remove (url);
				}
			}
		}

		[Test]
		public void HttpListenerDefaultServiceNames ()
		{
			using (var listener = new HttpListener ()) {
				listener.Prefixes.Add ("http://a.example:18080/");
				listener.Prefixes.Add ("https://b.example/c/");
				Assert.AreEqual (2, listener.DefaultServiceNames.Count, "added");
				Assert.IsTrue (listener.DefaultServiceNames.Contains ("http/B.EXAMPLE"), "name");
				listener.Prefixes.Remove ("https://b.example/c/");
				Assert.AreEqual (1, listener.DefaultServiceNames.Count, "removed");
				listener.Prefixes.Clear ();
				Assert.AreEqual (0, listener.DefaultServiceNames.Count, "cleared");
			}
		}
	}
}
