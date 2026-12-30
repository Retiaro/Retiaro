//
// AddInDomainServer.cs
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
using System.Runtime.Remoting;
using System.Threading;

namespace System.AddIn.Hosting
{
	sealed class AddInDomainServer : MarshalByRefObject
	{
		static AddInDomainServer current;

		AddInProcessServer process;
		int unloading;

		public static AddInDomainServer Current {
			get { return current; }
		}

		public static AddInDomainServer Create (AppDomain domain)
		{
			return (AddInDomainServer) domain.CreateInstanceAndUnwrap (typeof (AddInDomainServer).Assembly.FullName, typeof (AddInDomainServer).FullName);
		}

		public override object InitializeLifetimeService ()
		{
			return null;
		}

		public AppDomain Domain {
			get { return AppDomain.CurrentDomain; }
		}

		public int DomainId {
			get { return AppDomain.CurrentDomain.Id; }
		}

		public void OpenChannel ()
		{
			AddInChannel.Open ();
		}

		public void SetOwner (AddInProcessServer process)
		{
			this.process = process;
			current = this;
		}

		public IContract Activate (AddInToken token, bool ownsDomain)
		{
			IContract contract = AddInActivator.CreateContract (token);
			if (ownsDomain)
				AppDomain.CurrentDomain.SetData (AddInActivator.OwnerKey, contract);
			return contract;
		}

		public void RequestUnload ()
		{
			if (Interlocked.Exchange (ref unloading, 1) == 0)
				ThreadPool.QueueUserWorkItem (state => process.Unload (this, false));
		}
	}
}
