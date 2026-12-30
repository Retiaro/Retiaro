//
// System.Net.WebConnection
//
// Authors:
//	Gonzalo Paniagua Javier (gonzalo@ximian.com)
//      Martin Baulig <mabaul@microsoft.com>
//
// (C) 2003 Ximian, Inc (http://www.ximian.com)
// Copyright (c) 2017 Xamarin Inc. (http://www.xamarin.com)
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
using System.Security.Authentication;
using System.Security.Authentication.ExtendedProtection;
using System.IO;
using System.Collections;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.ExceptionServices;
using System.Diagnostics;
using Mono.Net.Security;

namespace System.Net
{
	enum ReadState
	{
		None,
		Status,
		Headers,
		Content,
		Aborted
	}

	class WebConnection : IDisposable
	{
		// The server or the proxy may keep the identity of a request for the whole connection.
		HttpWebRequest identity_owner;
		HttpWebRequest.ConnectionIdentity server_identity;
		HttpWebRequest.ConnectionIdentity proxy_identity;
		Stream networkStream;
		Socket socket;
		MonoTlsStream monoTlsStream;
		WebConnectionTunnel tunnel;
		int disposed;

		public ServicePoint ServicePoint {
			get;
		}

#if MONOTOUCH && !MONOTOUCH_TV && !MONOTOUCH_WATCH
		[System.Runtime.InteropServices.DllImport ("__Internal")]
		static extern void xamarin_start_wwan (string uri);
#endif

		public WebConnection (ServicePoint sPoint)
		{
			ServicePoint = sPoint;
		}

#if MONO_WEB_DEBUG
		internal static bool EnableWebDebug {
			get; set;
		}

		static WebConnection ()
		{
			if (Environment.GetEnvironmentVariable ("MONO_WEB_DEBUG") != null)
				EnableWebDebug = true;
		}
#endif

		[Conditional ("MONO_WEB_DEBUG")]
		internal static void Debug (string message, params object[] args)
		{
#if MONO_WEB_DEBUG
			if (EnableWebDebug)
				Console.Error.WriteLine (string.Format (message, args));
#endif
		}

		[Conditional ("MONO_WEB_DEBUG")]
		internal static void Debug (string message)
		{
#if MONO_WEB_DEBUG
			if (EnableWebDebug)
				Console.Error.WriteLine (message);
#endif
		}

		bool CanReuse ()
		{
			// The real condition is !(socket.Poll (0, SelectMode.SelectRead) || socket.Available != 0)
			// but if there's data pending to read (!) we won't reuse the socket.
			return (socket.Poll (0, SelectMode.SelectRead) == false);
		}

		bool CheckReusable ()
		{
			if (socket != null && socket.Connected) {
				try {
					if (CanReuse ())
						return true;
				} catch { }
			}

			return false;
		}

		async Task Connect (WebOperation operation, CancellationToken cancellationToken)
		{
			IPHostEntry hostEntry = ServicePoint.HostEntry;

			if (hostEntry == null || hostEntry.AddressList.Length == 0) {
#if MONOTOUCH && !MONOTOUCH_TV && !MONOTOUCH_WATCH
					xamarin_start_wwan (ServicePoint.Address.ToString ());
					hostEntry = ServicePoint.HostEntry;
					if (hostEntry == null) {
#endif
				var status = ServicePoint.UsesProxy ? WebExceptionStatus.ProxyNameResolutionFailure :
					WebExceptionStatus.NameResolutionFailure;
				throw new WebException ($"{GetStatusText (status)}: '{ServicePoint.Address.Host}'", status);
#if MONOTOUCH && !MONOTOUCH_TV && !MONOTOUCH_WATCH
					}
#endif
			}

			Exception connectException = null;

			// Start with the address that worked the last time, like .NET Framework.
			IPAddress[] addresses = hostEntry.AddressList;
			int first = Math.Max (Array.IndexOf (addresses, ServicePoint.LastAddress), 0);

			for (int i = 0; i < addresses.Length; i++) {
				IPAddress address = addresses [(first + i) % addresses.Length];
				operation.ThrowIfDisposed (cancellationToken);

				try {
					socket = new Socket (address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
				} catch (Exception se) {
					// The Socket ctor can throw if we run out of FD's
					throw GetException (WebExceptionStatus.ConnectFailure, se);
				}
				IPEndPoint remote = new IPEndPoint (address, ServicePoint.Address.Port);
				socket.NoDelay = !ServicePoint.UseNagleAlgorithm;
				try {
					ServicePoint.KeepAliveSetup (socket);
				} catch {
					// Ignore. Not supported in all platforms.
				}

				if (!ServicePoint.CallEndPointDelegate (socket, remote)) {
					Interlocked.Exchange (ref socket, null)?.Close ();
					continue;
				} else {
					try {
						operation.ThrowIfDisposed (cancellationToken);

						/*
						 * Socket.Tasks.cs from CoreFX introduces a new internal
						 * BeginConnect(EndPoint) overload, which will replace
						 * the one we're using from SocketTaskExtensions.cs.
						 *
						 * Our implementation of Socket.BeginConnect() does not
						 * invoke the callback when the request failed synchronously.
						 *
						 * Explicitly use our implementation from SocketTaskExtensions.cs here.
						 */
						await Task.Factory.FromAsync (
							(targetEndPoint, callback, state) => ((Socket)state).BeginConnect (targetEndPoint, callback, state),
							asyncResult => ((Socket)asyncResult.AsyncState).EndConnect (asyncResult),
							remote, socket).ConfigureAwait (false);
					} catch (ObjectDisposedException) {
						throw;
					} catch (Exception exc) {
						Interlocked.Exchange (ref socket, null)?.Close ();
						// Something went wrong, but we might have multiple IP Addresses
						// and need to probe them all.
						connectException = GetException (WebExceptionStatus.ConnectFailure, exc);
						continue;
					}
				}

				if (socket != null) {
					ServicePoint.LastAddress = address;
					return;
				}
			}

			if (connectException == null)
				connectException = GetException (WebExceptionStatus.ConnectFailure, null);

			throw connectException;
		}

#if MONO_WEB_DEBUG
		static int nextID, nextRequestID;
		readonly int id = ++nextID;
		public int ID => disposed != 0 ? -id : id;
#else
		internal readonly int ID;
#endif

		async Task<bool> CreateStream (WebOperation operation, bool reused, CancellationToken cancellationToken)
		{
#if MONO_WEB_DEBUG
			var requestID = ++nextRequestID;
#else
			var requestID = 0;
#endif

			try {
				var stream = new NetworkStream (socket, false);

				Debug ($"WC CREATE STREAM: Cnc={ID} {requestID} {reused} socket={socket.ID}");

				if (operation.Request.Address.Scheme == Uri.UriSchemeHttps) {
					if (!reused || monoTlsStream == null) {
						if (ServicePoint.UseConnect) {
							if (tunnel == null)
								tunnel = new WebConnectionTunnel (operation.Request, ServicePoint.Address);
							await tunnel.Initialize (stream, cancellationToken).ConfigureAwait (false);
							if (!tunnel.Success)
								return false;
						}
						monoTlsStream = new MonoTlsStream (operation.Request, stream);
						networkStream = await monoTlsStream.CreateStream (tunnel, cancellationToken).ConfigureAwait (false);
					}
					return true;
				}

				networkStream = stream;
				return true;
			} catch (Exception ex) {
				ex = HttpWebRequest.FlattenException (ex);
				Debug ($"WC CREATE STREAM EX: Cnc={ID} {requestID} {operation.Aborted} - {ex.Message}");
				if (operation.Aborted || monoTlsStream == null)
					throw GetException (WebExceptionStatus.ConnectFailure, ex);
				throw GetException (monoTlsStream.ExceptionStatus, monoTlsStream.ExceptionStatus == WebExceptionStatus.SecureChannelFailure && ex is AuthenticationException ? null : ex);
			} finally {
				Debug ($"WC CREATE STREAM DONE: Cnc={ID} {requestID}");
			}
		}

		internal async Task<WebRequestStream> InitConnection (WebOperation operation, CancellationToken cancellationToken)
		{
			Debug ($"WC INIT CONNECTION: Cnc={ID} Req={operation.Request.ID} Op={operation.ID}");

			bool reset = true;
		retry:
			operation.ThrowIfClosedOrDisposed (cancellationToken);

			var reused = CheckReusable ();
			Debug ($"WC INIT CONNECTION #1: Cnc={ID} Op={operation.ID} - {reused} - {operation.WriteBuffer != null} {operation.IsNtlmChallenge}");
			if (!reused) {
				CloseSocket ();
				if (reset)
					Reset ();
				try {
					await Connect (operation, cancellationToken).ConfigureAwait (false);
					Debug ($"WC INIT CONNECTION #2: Cnc={ID} Op={operation.ID} {socket.LocalEndPoint}");
				} catch (Exception ex) {
					Debug ($"WC INIT CONNECTION #2 FAILED: Cnc={ID} Op={operation.ID} - {ex.Message}\n{ex}");
					throw;
				}
			}

			operation.ReusedConnection = reused;
			var success = await CreateStream (operation, reused, cancellationToken).ConfigureAwait (false);

			Debug ($"WC INIT CONNECTION #3: Cnc={ID} Op={operation.ID} - {success}");
			if (!success) {
				if (tunnel?.Challenge == null)
					throw GetException (WebExceptionStatus.ProtocolError, null);

				if (tunnel.CloseConnection)
					CloseSocket ();
				reset = false;
				goto retry;
			}

			networkStream.ReadTimeout = operation.Request.ReadWriteTimeout;

			KeepIdentityOf (operation.Request);
			operation.ServerBinding = monoTlsStream?.ServerBinding;
			return new WebRequestStream (this, operation, networkStream, tunnel);
		}

		internal static WebException GetException (WebExceptionStatus status, Exception error)
		{
			if (error == null)
				return new WebException (GetStatusText (status), status);
			if (error is WebException wex)
				return wex;
			return new WebException (GetStatusText (status), status,
						 WebExceptionInternalStatus.RequestFatal, error);
		}

		static string GetStatusText (WebExceptionStatus status)
		{
			switch (status) {
			case WebExceptionStatus.NameResolutionFailure:
				return SR.net_webstatus_NameResolutionFailure;
			case WebExceptionStatus.ProxyNameResolutionFailure:
				return SR.net_webstatus_ProxyNameResolutionFailure;
			case WebExceptionStatus.ConnectFailure:
				return SR.net_webstatus_ConnectFailure;
			case WebExceptionStatus.ReceiveFailure:
				return SR.Format (SR.net_connclosed, SR.net_webstatus_ReceiveFailure);
			case WebExceptionStatus.SendFailure:
				return SR.Format (SR.net_connclosed, SR.net_webstatus_SendFailure);
			case WebExceptionStatus.KeepAliveFailure:
				return SR.Format (SR.net_connclosed, SR.net_webstatus_KeepAliveFailure);
			case WebExceptionStatus.ConnectionClosed:
				return SR.Format (SR.net_connclosed, SR.net_webstatus_ConnectionClosed);
			case WebExceptionStatus.TrustFailure:
				return SR.Format (SR.net_connclosed, SR.net_webstatus_TrustFailure);
			case WebExceptionStatus.SecureChannelFailure:
				return SR.Format (SR.net_requestaborted, SR.net_webstatus_SecureChannelFailure);
			case WebExceptionStatus.RequestCanceled:
				return SR.Format (SR.net_requestaborted, SR.net_webstatus_RequestCanceled);
			case WebExceptionStatus.ServerProtocolViolation:
				return SR.net_webstatus_ServerProtocolViolation + ".";
			default:
				return $"Error: {status}";
			}
		}

		internal static bool ReadLine (byte[] buffer, ref int start, int max, ref string output)
		{
			bool foundCR = false;
			StringBuilder text = new StringBuilder ();

			int c = 0;
			while (start < max) {
				c = (int)buffer[start++];

				if (c == '\n') {                        // newline
					if ((text.Length > 0) && (text[text.Length - 1] == '\r'))
						text.Length--;

					foundCR = false;
					break;
				} else if (foundCR) {
					text.Length--;
					break;
				}

				if (c == '\r')
					foundCR = true;


				text.Append ((char)c);
			}

			if (c != '\n' && c != '\r')
				return false;

			if (text.Length == 0) {
				output = null;
				return (c == '\n' || c == '\r');
			}

			if (foundCR)
				text.Length--;

			output = text.ToString ();
			return true;
		}

		internal bool CanReuseConnection (WebOperation operation)
		{
			lock (this) {
				if (Closed || currentOperation != null)
					return false;
				return AcceptsIdentityOf (operation.Request);
			}
		}

		bool AcceptsIdentityOf (HttpWebRequest request)
		{
			if (request == identity_owner)
				return true;
			if (server_identity != null && !(server_identity.UnsafeSharing && request.UnsafeAuthenticatedConnectionSharing && server_identity.Matches (request)))
				return false;
			return proxy_identity == null || proxy_identity.Matches (request);
		}

		internal ChannelBinding GetChannelBinding (ChannelBindingKind kind)
		{
#if SECURITY_DEP
			return monoTlsStream?.SslStream?.GetChannelBinding (kind);
#else
			return null;
#endif
		}

		void KeepIdentityOf (HttpWebRequest request)
		{
			lock (this) {
				var server = request.GetConnectionIdentity (false);
				var proxy = tunnel?.Identity ?? request.GetConnectionIdentity (true);
				if (server == null && proxy == null)
					return;
				identity_owner = request;
				server_identity = server ?? server_identity;
				proxy_identity = proxy ?? proxy_identity;
			}
		}

		void Reset ()
		{
			lock (this) {
				tunnel = null;
				identity_owner = null;
				server_identity = proxy_identity = null;
			}
		}

		void Close (bool reset)
		{
			lock (this) {
				CloseSocket ();
				if (reset)
					Reset ();
			}
		}

		void CloseSocket ()
		{
			lock (this) {
				Debug ($"WC CLOSE SOCKET: Cnc={ID} NS={networkStream} TLS={monoTlsStream}");
				if (networkStream != null) {
					try {
						networkStream.Dispose ();
					} catch { }
					networkStream = null;
				}

				if (monoTlsStream != null) {
					try {
						monoTlsStream.Dispose ();
					} catch { }
					monoTlsStream = null;
				}

				if (socket != null) {
					try {
						socket.Dispose ();
					} catch { }
					socket = null;
				}

				monoTlsStream = null;
			}
		}

		DateTime idleSince;
		WebOperation currentOperation;

		public bool Closed => disposed != 0;

		public bool Busy {
			get { return currentOperation != null; }
		}

		public DateTime IdleSince {
			get { return idleSince; }
		}

		public bool StartOperation (WebOperation operation, bool reused)
		{
			lock (this) {
				if (Closed)
					return false;
				if (Interlocked.CompareExchange (ref currentOperation, operation, null) != null)
					return false;

				idleSince = DateTime.UtcNow + TimeSpan.FromDays (3650);

				if (reused && !AcceptsIdentityOf (operation.Request)) {
					Debug ($"WC START - CAN'T REUSE: Cnc={ID} Op={operation.ID}");
					Close (true);
				}

				operation.RegisterRequest (ServicePoint, this);
				Debug ($"WC START: Cnc={ID} Op={operation.ID}");
			}

			operation.Run ();
			return true;
		}

		public bool Continue (WebOperation next)
		{
			lock (this) {
				if (Closed)
					return false;

				Debug ($"WC CONTINUE: Cnc={ID} connected={socket?.Connected} next={next?.ID} current={currentOperation?.ID}");
				if (socket == null || !socket.Connected ||
				    !(next != null ? AcceptsIdentityOf (next.Request) : server_identity == null || server_identity.UnsafeSharing)) {
					Close (true);
					return false;
				}

				currentOperation = next;

				if (next == null)
					return true;

				// Ok, we got another connection.  Let's run it!
				next.RegisterRequest (ServicePoint, this);
			}

			next.Run ();
			return true;
		}

		void Dispose (bool disposing)
		{
			if (Interlocked.CompareExchange (ref disposed, 1, 0) != 0)
				return;
			Debug ($"WC DISPOSE: Cnc={ID}");
			Close (true);
		}

		public void Dispose ()
		{
			Dispose (true);
		}

	}
}

