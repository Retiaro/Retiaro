//
// AddInProcessServer.cs
//
// Author:
//	Piery Garot (piery@garot.net)
//
// Copyright (C) 2026 Piery Garot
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

using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.Remoting;
using System.Security;
using System.Threading;

namespace System.AddIn.Hosting
{
	sealed class AddInProcessServer : MarshalByRefObject
	{
		public const string ObjectName = "AddInProcess";

		public static readonly AddInProcessServer Current = new AddInProcessServer ();

		readonly Dictionary<int, AppDomain> domains = new Dictionary<int, AppDomain> ();
		readonly ManualResetEvent closed = new ManualResetEvent (false);
		AddInProcessMonitor monitor;
		int starting;
		bool closing;
		bool keepAlive;

		public override object InitializeLifetimeService ()
		{
			return null;
		}

		public static void Run (string name, int parent)
		{
			using (EventWaitHandle ready = EventWaitHandle.OpenExisting (name)) {
				AddInChannel.Open (name);
				RemotingServices.Marshal (Current, ObjectName);
				Process host = Process.GetProcessById (parent);
				host.EnableRaisingEvents = true;
				host.Exited += (sender, e) => Current.closed.Set ();
				if (host.HasExited)
					return;
				ready.Set ();
				Current.closed.WaitOne ();
			}
			Environment.Exit (0);
		}

		public void SetMonitor (AddInProcessMonitor monitor)
		{
			this.monitor = monitor;
		}

		public bool KeepAlive {
			set { keepAlive = value; }
		}

		public AddInDomainServer CreateDomain (string name, string file, PermissionSet permissions)
		{
			lock (domains) {
				if (closing)
					return null;
				starting++;
			}
			try {
				return StartDomain (name, file, permissions);
			} finally {
				lock (domains)
					starting--;
			}
		}

		AddInDomainServer StartDomain (string name, string file, PermissionSet permissions)
		{
			AppDomainSetup setup = new AppDomainSetup ();
			setup.ApplicationBase = Path.GetDirectoryName (file);
			setup.ConfigurationFile = file + ".config";
			AppDomain domain = AppDomain.CreateDomain (name, AppDomain.CurrentDomain.Evidence, setup, permissions);
			if (monitor != null)
				AddInDomainServer.Create (domain).OpenChannel ();
			AddInDomainServer server = AddInDomainServer.Create (domain);
			server.SetOwner (this);
			lock (domains)
				domains.Add (domain.Id, domain);
			return server;
		}

		public void Unload (AddInDomainServer server, bool wait)
		{
			AppDomain domain;
			int id;
			try {
				id = server.DomainId;
			} catch (AppDomainUnloadedException) {
				return;
			}
			lock (domains) {
				if (!domains.TryGetValue (id, out domain))
					return;
				domains.Remove (id);
			}

			Exception error = null;
			Thread thread = new Thread (() => {
				try {
					AppDomain.Unload (domain);
				} catch (AppDomainUnloadedException) {
				} catch (CannotUnloadAppDomainException e) {
					error = e;
				}
				CloseIfUnused ();
			});
			thread.IsBackground = true;
			thread.Start ();
			if (wait)
				thread.Join ();
			if (wait && error != null)
				throw error;
		}

		void CloseIfUnused ()
		{
			lock (domains) {
				if (monitor == null || keepAlive || closing || starting > 0 || domains.Count > 0)
					return;
				closing = true;
			}
			if (!Close ()) {
				lock (domains)
					closing = false;
			}
		}

		public bool Close ()
		{
			try {
				if (!monitor.CanClose ())
					return false;
			} catch (Exception e) when (AddInChannel.IsClosed (e)) {
			}
			ThreadPool.QueueUserWorkItem (state => closed.Set ());
			return true;
		}
	}
}
