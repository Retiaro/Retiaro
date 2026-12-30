//
// System.Net.EndPointManager
//
// Author:
//	Gonzalo Paniagua Javier (gonzalo@ximian.com)
//
// Copyright (c) 2005 Novell, Inc. (http://www.novell.com)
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

using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
namespace System.Net {
	sealed class EndPointManager
	{
		// Dictionary<IPAddress, Dictionary<int, EndPointListener>>
		static Hashtable ip_to_endpoints = new Hashtable ();
		
		private EndPointManager ()
		{
		}

		public static void AddListener (HttpListener listener)
		{
			ArrayList added = new ArrayList ();
			try {
				lock (ip_to_endpoints) {
					foreach (string prefix in listener.Prefixes) {
						AddPrefixInternal (prefix, listener);
						added.Add (prefix);
					}
				}
			} catch {
				foreach (string prefix in added) {
					RemovePrefix (prefix, listener);
				}
				throw;
			}
		}

		public static void AddPrefix (string prefix, HttpListener listener)
		{
			lock (ip_to_endpoints) {
				AddPrefixInternal (prefix, listener);
			}
		}

		static void AddPrefixInternal (string p, HttpListener listener)
		{
			ListenerPrefix lp = new ListenerPrefix (p);
			if (lp.Path.IndexOf ('%') != -1)
				throw new HttpListenerException (400, "Invalid path.");

			if (lp.Path.IndexOf ("//", StringComparison.Ordinal) != -1) // TODO: Code?
				throw new HttpListenerException (400, "Invalid path.");

			// Listens on all the interfaces when no address of the host can be used.
			if (!AddPrefix (lp, listener, GetAddresses (lp.Host)))
				AddPrefix (lp, listener, new [] { IPAddress.Any, IPAddress.IPv6Any });
		}

		static bool AddPrefix (ListenerPrefix lp, HttpListener listener, IPAddress [] addresses)
		{
			var added = new List<EndPointListener> ();
			SocketException error = null;
			foreach (IPAddress address in addresses) {
				try {
					EndPointListener epl = GetEPListener (address, lp.Port, listener, lp.Secure);
					epl.AddPrefix (lp, listener);
					added.Add (epl);
				} catch (SocketException e) when (IsMissingAddress (e.SocketErrorCode)) {
					error = e;
				} catch {
					foreach (EndPointListener epl in added)
						epl.RemovePrefix (lp, listener);
					throw;
				}
			}
			if (added.Count == 0 && error != null && Array.IndexOf (addresses, IPAddress.Any) >= 0)
				throw error;
			return added.Count > 0;
		}

		static bool IsMissingAddress (SocketError error)
		{
			switch (error) {
			case SocketError.AddressFamilyNotSupported:
			case SocketError.AddressNotAvailable:
			case SocketError.ProtocolNotSupported:
				return true;
			default:
				return false;
			}
		}

		static IPAddress [] GetAddresses (string host)
		{
			IPAddress address;
			if (host == "*" || host == "+")
				return new [] { IPAddress.Any, IPAddress.IPv6Any };
			if (IPAddress.TryParse (host, out address))
				return new [] { address };
			if (string.Equals (host, "localhost", StringComparison.OrdinalIgnoreCase))
				return new [] { IPAddress.Loopback, IPAddress.IPv6Loopback };
			try {
				return Dns.GetHostAddresses (host);
			} catch (SocketException) {
				return new IPAddress [0];
			}
		}

		static EndPointListener GetEPListener (IPAddress addr, int port, HttpListener listener, bool secure)
		{
			Hashtable p = (Hashtable) ip_to_endpoints [addr];  // Dictionary<int, EndPointListener>
			EndPointListener epl = p == null ? null : (EndPointListener) p [port];
			if (epl == null) {
				epl = new EndPointListener (listener, addr, port, secure);
				if (p == null) {
					p = new Hashtable ();
					ip_to_endpoints [addr] = p;
				}
				p [port] = epl;
			}

			return epl;
		}

		static void RemovePrefix (ListenerPrefix lp, HttpListener listener)
		{
			var listeners = new List<EndPointListener> ();
			foreach (Hashtable p in ip_to_endpoints.Values) {
				var epl = (EndPointListener) p [lp.Port];
				if (epl != null)
					listeners.Add (epl);
			}
			foreach (EndPointListener epl in listeners)
				epl.RemovePrefix (lp, listener);
		}

		public static void RemoveEndPoint (EndPointListener epl, IPEndPoint ep)
		{
			lock (ip_to_endpoints) {
				// Dictionary<int, EndPointListener> p
				Hashtable p = null;
				p = (Hashtable) ip_to_endpoints [ep.Address];
				p.Remove (ep.Port);
				if (p.Count == 0) {
					ip_to_endpoints.Remove (ep.Address);
				}
				epl.Close ();
			}
		}

		public static void RemoveListener (HttpListener listener)
		{
			lock (ip_to_endpoints) {
				foreach (string prefix in listener.Prefixes) {
					RemovePrefixInternal (prefix, listener);
				}
			}
		}

		public static void RemovePrefix (string prefix, HttpListener listener)
		{
			lock (ip_to_endpoints) {
				RemovePrefixInternal (prefix, listener);
			}
		}

		static void RemovePrefixInternal (string prefix, HttpListener listener)
		{
			ListenerPrefix lp = new ListenerPrefix (prefix);
			if (lp.Path.IndexOf ('%') != -1)
				return;

			if (lp.Path.IndexOf ("//", StringComparison.Ordinal) != -1)
				return;

			RemovePrefix (lp, listener);
		}
	}
}

