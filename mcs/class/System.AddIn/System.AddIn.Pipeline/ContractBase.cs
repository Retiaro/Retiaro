//
// ContractBase.cs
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

using System.AddIn.Contract;
using System.AddIn.Hosting;
using System.Collections.Generic;
using System.Runtime.Remoting;
using System.Runtime.Remoting.Lifetime;

namespace System.AddIn.Pipeline
{
	public class ContractBase : MarshalByRefObject, IContract, ISponsor
	{
		static readonly Random random = new Random ();

		readonly List<int> tokens = new List<int> ();
		ILease lease;
		bool released;

		public virtual IContract QueryContract (string contractIdentifier)
		{
			if (contractIdentifier == null)
				throw new ArgumentNullException ("contractIdentifier");
			foreach (Type type in GetType ().GetInterfaces ()) {
				if (typeof (IContract).IsAssignableFrom (type) && type.AssemblyQualifiedName == contractIdentifier)
					return this;
			}
			return null;
		}

		public virtual int GetRemoteHashCode ()
		{
			return GetHashCode ();
		}

		public virtual bool RemoteEquals (IContract contract)
		{
			return Equals (contract);
		}

		public virtual string RemoteToString ()
		{
			return ToString ();
		}

		public int AcquireLifetimeToken ()
		{
			lock (tokens) {
				if (released)
					throw new InvalidOperationException ("All the lifetime tokens of this contract have been revoked.");

				int token;
				lock (random) {
					do {
						token = random.Next ();
					} while (tokens.Contains (token));
				}
				tokens.Add (token);

				if (lease == null) {
					lease = RemotingServices.GetLifetimeService (this) as ILease;
					if (lease != null)
						lease.Register (this);
				}
				return token;
			}
		}

		public void RevokeLifetimeToken (int token)
		{
			lock (tokens) {
				if (!tokens.Remove (token))
					throw new InvalidOperationException ("This lifetime token is unknown.");
				if (tokens.Count > 0)
					return;
				released = true;
				if (lease != null)
					lease.Unregister (this);
			}

			try {
				OnFinalRevoke ();
			} finally {
				AddInActivator.OnContractReleased (this);
			}
		}

		protected virtual void OnFinalRevoke ()
		{
		}

		public TimeSpan Renewal (ILease lease)
		{
			if (lease == null)
				throw new ArgumentNullException ("lease");
			lock (tokens)
				return tokens.Count > 0 ? lease.InitialLeaseTime : TimeSpan.Zero;
		}
	}
}
