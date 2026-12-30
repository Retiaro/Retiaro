//
// MonoTests.Remoting.IpcChannelTests.cs
//
// Authors:
// 	Robert Jordan (robertj@gmx.net)
//


using System;
using System.Collections;
using System.Runtime.InteropServices;
using System.Runtime.Remoting;
using System.Runtime.Remoting.Channels;
using System.Runtime.Remoting.Channels.Ipc;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using NUnit.Framework;

namespace MonoTests.Remoting
{
	[TestFixture]
	public class IpcChannelTest
	{
		[Test]
		public void Bug81653 ()
		{
			IpcClientChannel c = new IpcClientChannel ();
			ChannelDataStore cd = new ChannelDataStore (new string[] { "foo" });
			string objectUri;
			c.CreateMessageSink (null, cd, out objectUri);
		}

		[Test]
		public void Bug609381 ()
		{
			string portName = "ipc" + Guid.NewGuid ().ToString ("N");
			string objUri = "ipcserver609381.rem";
			string url = String.Format ("ipc://{0}/{1}", portName, objUri);

			IpcChannel serverChannel = new IpcChannel (portName);
			ChannelServices.RegisterChannel (serverChannel);

			RemotingServices.Marshal (new Server (), objUri);

			Server client = (Server) RemotingServices.Connect (typeof (Server), url);
			
			int count = 10 * 1024 * 1024;
			byte[] sendBuf = new byte[count];
			sendBuf [sendBuf.Length - 1] = 41;
			
			byte[] recvBuf = client.Send (sendBuf);

			Assert.IsNotNull (recvBuf);
			Assert.AreNotSame (sendBuf, recvBuf);
			Assert.AreEqual (count, recvBuf.Length);
			Assert.AreEqual (42, recvBuf [recvBuf.Length - 1]);

			sendBuf = null;
			recvBuf = null;

			ChannelServices.UnregisterChannel (serverChannel);
		}

		[Test]
		public void ManyCalls ()
		{
			string portName = "ipc" + Guid.NewGuid ().ToString ("N");
			IpcChannel channel = new IpcChannel (portName);
			ChannelServices.RegisterChannel (channel, false);
			try {
				RemotingServices.Marshal (new Server (), "manycalls.rem");
				Server client = (Server) RemotingServices.Connect (typeof (Server), "ipc://" + portName + "/manycalls.rem");
				Exception error = null;
				Thread[] threads = new Thread [4];
				for (int i = 0; i < threads.Length; i++) {
					threads [i] = new Thread (() => {
						try {
							for (int j = 0; j < 500; j++)
								Assert.AreEqual (j % 100 + 1, client.Send (new byte [] { (byte) (j % 100) }) [0]);
						} catch (Exception e) {
							error = e;
						}
					});
					threads [i].Start ();
				}
				foreach (Thread thread in threads)
					thread.Join ();
				Assert.IsNull (error);
			} finally {
				ChannelServices.UnregisterChannel (channel);
			}
		}

		[DllImport ("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
		static extern SafeFileHandle CreateFileW (string name, uint access, int share, IntPtr security, int disposition, int flags, IntPtr template);

		[Test]
		public void PipeExistsAfterCreation ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("Named pipes are only used on Windows.");

			for (int i = 0; i < 100; i++) {
				string portName = "ipc" + Guid.NewGuid ().ToString ("N");
				IpcServerChannel channel = new IpcServerChannel (portName);
				using (SafeFileHandle pipe = CreateFileW (@"\\.\pipe\" + portName, 0xc0000000, 0, IntPtr.Zero, 3, 0, IntPtr.Zero)) {
					int error = Marshal.GetLastWin32Error ();
					channel.StopListening (null);
					Assert.IsFalse (pipe.IsInvalid, "#" + i + ": " + error);
				}
			}
		}

		[Test]
		public void ConnectWithoutServer ()
		{
			IpcClientChannel sender = new IpcClientChannel ("sender", null);
			ChannelServices.RegisterChannel (sender, false);
			try {
				Server client = (Server) RemotingServices.Connect (typeof (Server), "ipc://ipc" + Guid.NewGuid ().ToString ("N") + "/missing.rem");
				try {
					client.Send (new byte [1]);
					Assert.Fail ();
				} catch (RemotingException) {
				}
			} finally {
				ChannelServices.UnregisterChannel (sender);
			}
		}

		class Server : MarshalByRefObject
		{
			public byte[] Send (byte[] payload)
			{
				payload [payload.Length - 1]++;
				return payload;
			}
		}

                [Test]
		public void TestCtor2 ()
		{
			string channelName = Guid.NewGuid ().ToString ("N");
			string portName = "ipc" + Guid.NewGuid ().ToString ("N");
			string url = String.Format ("ipc://{0}/server.rem", portName);

			IpcServerChannel chan = new IpcServerChannel (channelName, portName);
			string[] uris = chan.GetUrlsForUri ("server.rem");
			Assert.IsNotNull (uris);
			AssertHelper.Greater (uris.Length, 0);

			bool found = false;
			foreach (string s in uris) {
				if (s == url) {
					found = true;
					break;
				}
			}
			Assert.IsTrue (found);
		}

		[Test]
		public void TestCtor3 ()
		{
			string portName = "ipc" + Guid.NewGuid ().ToString ("N");
			string url = String.Format ("ipc://{0}/server.rem", portName);

			Hashtable props = new Hashtable ();
			props ["portName"] = portName;
			IpcChannel chan = new IpcChannel (props, null, null);
			string[] uris = chan.GetUrlsForUri ("server.rem");
			Assert.IsNotNull (uris);
			AssertHelper.Greater (uris.Length, 0);

			bool found = false;
			foreach (string s in uris) {
				if (s == url) {
					found = true;
					break;
				}
			}
			Assert.IsTrue (found);
		}

		static void CheckSecured (IChannel channel, bool expected)
		{
			ISecurableChannel securable = channel as ISecurableChannel;
			Assert.IsNotNull (securable, channel.GetType ().Name);
			Assert.AreEqual (expected, securable.IsSecured, channel.GetType ().Name);
		}

		[Test]
		public void SecureProperty ()
		{
			foreach (object secure in new object [] { null, "false", "true", true }) {
				bool expected = secure != null && Convert.ToBoolean (secure);
				Hashtable props = new Hashtable ();
				if (secure != null)
					props ["secure"] = secure;
				CheckSecured (new IpcClientChannel (props, null), expected);
				props ["portName"] = "ipc" + Guid.NewGuid ().ToString ("N");
				CheckSecured (new IpcServerChannel (props, null), expected);
				props ["portName"] = "ipc" + Guid.NewGuid ().ToString ("N");
				CheckSecured (new IpcChannel (props, null, null), expected);
			}
		}

		[Test]
		public void RegisterChannelEnsureSecurity ()
		{
			IpcChannel channel = new IpcChannel ("ipc" + Guid.NewGuid ().ToString ("N"));
			ChannelServices.RegisterChannel (channel, true);
			try {
				CheckSecured (channel, true);
			} finally {
				ChannelServices.UnregisterChannel (channel);
			}
		}
	}
}

