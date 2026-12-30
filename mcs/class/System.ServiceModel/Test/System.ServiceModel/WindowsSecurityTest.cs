//
// WindowsSecurityTest.cs - the default security of the WCF bindings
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

using System;
using System.Net;
using System.Net.Sockets;
using System.Security.Principal;
using System.ServiceModel;
using System.ServiceModel.Channels;

using NUnit.Framework;

namespace MonoTests.System.ServiceModel
{
	[TestFixture]
	public class WindowsSecurityTest
	{
		[ServiceContract]
		public interface IWho
		{
			[OperationContract]
			[TransactionFlow (TransactionFlowOption.Allowed)]
			string Who (string text);
		}

		public class Who : IWho
		{
			string IWho.Who (string text)
			{
				ServiceSecurityContext context = ServiceSecurityContext.Current;
				return text + "|" + (context == null || context.WindowsIdentity == null ? "" : context.WindowsIdentity.Name);
			}
		}

		static int FreePort ()
		{
			var listener = new TcpListener (IPAddress.Loopback, 0);
			listener.Start ();
			int port = ((IPEndPoint) listener.LocalEndpoint).Port;
			listener.Stop ();
			return port;
		}

		static string Call (Binding server, Binding client, string address, EndpointIdentity identity = null)
		{
			server.SendTimeout = server.ReceiveTimeout = client.SendTimeout = client.ReceiveTimeout = TimeSpan.FromSeconds (30);
			server.OpenTimeout = server.CloseTimeout = client.OpenTimeout = client.CloseTimeout = TimeSpan.FromSeconds (30);
			var host = new ServiceHost (typeof (Who));
			host.AddServiceEndpoint (typeof (IWho), server, address);
			host.Open ();
			try {
				var factory = new ChannelFactory<IWho> (client, new EndpointAddress (new Uri (address), identity));
				try {
					string result = factory.CreateChannel ().Who ("hello");
					factory.Close ();
					return result;
				} finally {
					factory.Abort ();
				}
			} finally {
				host.Abort ();
			}
		}

		static string Expected {
			get { return "hello|" + WindowsIdentity.GetCurrent ().Name; }
		}

		static void WindowsOnly ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("Windows only.");
		}

		static string Tcp {
			get { return "net.tcp://localhost:" + FreePort () + "/who"; }
		}

		static string Pipe {
			get { return "net.pipe://localhost/" + Guid.NewGuid ().ToString ("N"); }
		}

		static string Http {
			get { return "http://localhost:" + FreePort () + "/who"; }
		}

		[Test]
		public void NetTcp ()
		{
			WindowsOnly ();
			Assert.AreEqual (Expected, Call (new NetTcpBinding (), new NetTcpBinding (), Tcp));
		}

		[Test]
		public void NetNamedPipe ()
		{
			WindowsOnly ();
			Assert.AreEqual (Expected, Call (new NetNamedPipeBinding (), new NetNamedPipeBinding (), Pipe));
		}

		[Test]
		public void WSHttp ()
		{
			WindowsOnly ();
			Assert.AreEqual (Expected, Call (new WSHttpBinding (), new WSHttpBinding (), Http));
		}

		[TestCase (HttpClientCredentialType.Ntlm)]
		[TestCase (HttpClientCredentialType.Windows)]
		public void BasicHttp (HttpClientCredentialType type)
		{
			WindowsOnly ();
			Func<Binding> binding = () => {
				var http = new BasicHttpBinding (BasicHttpSecurityMode.TransportCredentialOnly);
				http.Security.Transport.ClientCredentialType = type;
				return http;
			};
			Assert.AreEqual (Expected, Call (binding (), binding (), Http));
		}

		static void Refused (Binding server, Binding client, string address, string message)
		{
			var e = Assert.Catch<CommunicationException> (() => Call (server, client, address), message);
			Assert.IsFalse (e is EndpointNotFoundException, message + ": " + e);
		}

		// A program without security must not reach one that asks for it, nor the opposite.
		[Test]
		public void SecurityMismatch ()
		{
			WindowsOnly ();
			Refused (new NetTcpBinding (), new NetTcpBinding (SecurityMode.None), Tcp, "tcp 1");
			Refused (new NetTcpBinding (SecurityMode.None), new NetTcpBinding (), Tcp, "tcp 2");
			Refused (new WSHttpBinding (), new WSHttpBinding (SecurityMode.None), Http, "http 1");
			Refused (new WSHttpBinding (SecurityMode.None), new WSHttpBinding (), Http, "http 2");
		}

		// Without a coordinator of transactions, the call must fail instead of leaving the transaction out.
		[Test]
		public void TransactionFlowIsNotSilentlyIgnored ()
		{
			WindowsOnly ();
			if (Type.GetType ("Mono.Runtime") == null)
				Assert.Ignore (".NET Framework flows transactions.");
			var e = Assert.Catch<Exception> (() => Call (new NetTcpBinding { TransactionFlow = true }, new NetTcpBinding { TransactionFlow = true }, Tcp));
			Assert.IsFalse (e is NotImplementedException || e is TimeoutException || e is EndpointNotFoundException, e.ToString ());
		}
	}
}
