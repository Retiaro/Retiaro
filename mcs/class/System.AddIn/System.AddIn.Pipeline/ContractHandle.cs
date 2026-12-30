//
// ContractHandle.cs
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
using System.Threading;

namespace System.AddIn.Pipeline
{
	public class ContractHandle : IDisposable
	{
		IContract contract;
		readonly int token;
		int disposed;

		public ContractHandle (IContract contract)
		{
			if (contract == null) {
				disposed = 1;
				throw new ArgumentNullException ("contract");
			}
			disposed = 1;
			token = contract.AcquireLifetimeToken ();
			this.contract = contract;
			disposed = 0;
		}

		~ContractHandle ()
		{
			Dispose (false);
		}

		public IContract Contract {
			get { return contract; }
		}

		public void Dispose ()
		{
			Dispose (true);
			GC.SuppressFinalize (this);
		}

		protected virtual void Dispose (bool disposing)
		{
			if (Interlocked.Exchange (ref disposed, 1) != 0)
				return;

			if (disposing)
				Revoke ();
			else if (!Environment.HasShutdownStarted && !AppDomain.CurrentDomain.IsFinalizingForUnload ())
				ThreadPool.QueueUserWorkItem (state => RevokeInBackground ());
		}

		void RevokeInBackground ()
		{
			try {
				Revoke ();
			} catch (Exception) {
			}
		}

		void Revoke ()
		{
			IContract target = contract;
			contract = null;
			try {
				target.RevokeLifetimeToken (token);
			} catch (AppDomainUnloadedException) {
			} catch (Exception e) when (AddInChannel.IsClosed (e)) {
			}
		}

		public static IContract AppDomainOwner (AppDomain domain)
		{
			if (domain == null)
				throw new ArgumentNullException ("domain");
			return (IContract) domain.GetData (AddInActivator.OwnerKey);
		}

		public static bool ContractOwnsAppDomain (IContract contract, AppDomain domain)
		{
			if (contract == null)
				throw new ArgumentNullException ("contract");
			IContract owner = AppDomainOwner (domain);
			return owner != null && (owner == contract || owner.RemoteEquals (contract));
		}
	}
}
