//
// AddInProcess.cs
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

using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Threading;

namespace System.AddIn.Hosting
{
	public sealed class AddInProcess
	{
		static readonly TimeSpan exitTimeout = TimeSpan.FromSeconds (10);
		static readonly AddInProcess current = new AddInProcess (AddInProcessServer.Current);

		readonly object sync = new object ();
		readonly Platform platform;
		readonly bool isCurrentProcess;
		TimeSpan startupTimeout = TimeSpan.FromSeconds (10);
		volatile Process process;
		AddInProcessServer server;
		bool keepAlive;

		public event EventHandler<CancelEventArgs> ShuttingDown;

		public AddInProcess ()
			: this (Platform.Host)
		{
		}

		public AddInProcess (Platform platform)
		{
			if (platform < Platform.Host || platform > Platform.ARM)
				throw new ArgumentOutOfRangeException ("platform");
			this.platform = platform;
		}

		AddInProcess (AddInProcessServer server)
		{
			this.server = server;
			platform = Platform.Host;
			isCurrentProcess = true;
		}

		internal static AddInProcess Current {
			get { return current; }
		}

		internal AddInProcessServer Server {
			get {
				lock (sync) {
					if (server == null || !IsRunning)
						Start ();
					return server;
				}
			}
		}

		public TimeSpan StartupTimeout {
			get { return startupTimeout; }
			set {
				if (value < TimeSpan.Zero)
					throw new ArgumentOutOfRangeException ("value");
				startupTimeout = value;
			}
		}

		public Platform Platform {
			get { return platform; }
		}

		public int ProcessId {
			get {
				if (isCurrentProcess)
					return Process.GetCurrentProcess ().Id;
				Process running = process;
				return running != null ? running.Id : -1;
			}
		}

		public bool IsCurrentProcess {
			get { return isCurrentProcess; }
		}

		public bool KeepAlive {
			get { return keepAlive; }
			set {
				lock (sync) {
					keepAlive = value;
					if (!isCurrentProcess && IsRunning)
						server.KeepAlive = value;
				}
			}
		}

		bool IsRunning {
			get {
				Process running = process;
				return isCurrentProcess || (running != null && !running.HasExited);
			}
		}

		public bool Start ()
		{
			if (isCurrentProcess)
				throw new InvalidOperationException ("The current process is already started.");
			lock (sync) {
				if (IsRunning)
					return false;
				AddInChannel.Open ();
				string name = Guid.NewGuid ().ToString ();
				using (EventWaitHandle ready = new EventWaitHandle (false, EventResetMode.ManualReset, name)) {
					ProcessStartInfo info = new ProcessStartInfo (GetExecutable (), String.Format ("{0} {1}", name, Process.GetCurrentProcess ().Id));
					info.UseShellExecute = false;
					info.CreateNoWindow = true;
					Stopwatch watch = Stopwatch.StartNew ();
					Process started = Process.Start (info);
					try {
						if (!ready.WaitOne (startupTimeout))
							throw new InvalidOperationException ("The add-in process did not start in time.");
						server = Connect (name, started, watch);
					} catch {
						Kill (started);
						throw;
					}
					process = started;
				}
				return true;
			}
		}

		AddInProcessServer Connect (string name, Process started, Stopwatch watch)
		{
			AddInProcessServer connected = (AddInProcessServer) Activator.GetObject (typeof (AddInProcessServer), "ipc://" + name + "/" + AddInProcessServer.ObjectName);
			while (true) {
				try {
					connected.SetMonitor (new AddInProcessMonitor (this));
					connected.KeepAlive = keepAlive;
					return connected;
				} catch (Exception e) when (AddInChannel.IsClosed (e) && !started.HasExited && watch.Elapsed < startupTimeout) {
					Thread.Sleep (10);
				}
			}
		}

		static void Kill (Process process)
		{
			try {
				process.Kill ();
			} catch (InvalidOperationException) {
			} catch (Win32Exception) {
			}
		}

		public bool Shutdown ()
		{
			if (isCurrentProcess)
				throw new InvalidOperationException ("The current process cannot be shut down.");
			Process running;
			lock (sync)
				running = process;
			if (running == null)
				return false;
			if (!running.HasExited) {
				try {
					if (!server.Close ())
						return false;
				} catch (Exception e) when (AddInChannel.IsClosed (e)) {
				}
				if (!running.WaitForExit ((int) exitTimeout.TotalMilliseconds))
					Kill (running);
			}
			Forget (running);
			return true;
		}

		void Forget (Process ended)
		{
			lock (sync) {
				if (process == ended)
					process = null;
			}
		}

		internal bool OnShuttingDown ()
		{
			CancelEventArgs args = new CancelEventArgs ();
			EventHandler<CancelEventArgs> handler = ShuttingDown;
			if (handler != null)
				handler (this, args);
			if (args.Cancel)
				return false;
			process = null;
			return true;
		}

		internal AddInEnvironment CreateEnvironment (string name, string file, PermissionSet permissions)
		{
			AddInDomainServer domain;
			while ((domain = Server.CreateDomain (name, file, permissions)) == null)
				Thread.Sleep (10);
			return new AddInEnvironment (this, domain);
		}

		internal void Unload (AddInDomainServer domain)
		{
			if (IsRunning)
				server.Unload (domain, true);
		}

		string GetExecutable ()
		{
			bool x86 = platform == Platform.X86 || platform == Platform.ARM || (platform == Platform.Host && !Environment.Is64BitProcess);
			string folder = Path.Combine (Environment.GetFolderPath (Environment.SpecialFolder.Windows), "Microsoft.NET",
				Environment.Is64BitProcess ? "Framework64" : "Framework", "v" + Environment.Version.ToString (3));
			return Path.Combine (folder, x86 ? "AddInProcess32.exe" : "AddInProcess.exe");
		}
	}
}
