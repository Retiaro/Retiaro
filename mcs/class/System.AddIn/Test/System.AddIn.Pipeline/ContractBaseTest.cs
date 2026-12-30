//
// ContractBaseTest.cs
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

using System;
using System.AddIn.Contract;
using System.AddIn.Pipeline;
using System.Runtime.Remoting;
using System.Runtime.Remoting.Lifetime;

using NUnit.Framework;

namespace MonoTests.System.AddIn.Pipeline
{
	[TestFixture]
	public class ContractBaseTest
	{
		class TestContract : ContractBase
		{
			public int Revoked;

			protected override void OnFinalRevoke ()
			{
				Revoked++;
			}
		}

		[Test]
		public void LifetimeTokens ()
		{
			TestContract contract = new TestContract ();
			int first = contract.AcquireLifetimeToken ();
			int second = contract.AcquireLifetimeToken ();
			Assert.AreNotEqual (first, second);
			contract.RevokeLifetimeToken (first);
			Assert.AreEqual (0, contract.Revoked);
			Assert.Throws<InvalidOperationException> (() => contract.RevokeLifetimeToken (first));
			contract.RevokeLifetimeToken (second);
			Assert.AreEqual (1, contract.Revoked);
			Assert.Throws<InvalidOperationException> (() => contract.AcquireLifetimeToken ());
		}

		[Test]
		public void QueryContract ()
		{
			TestContract contract = new TestContract ();
			Assert.AreSame (contract, contract.QueryContract (typeof (IContract).AssemblyQualifiedName));
			Assert.IsNull (contract.QueryContract (typeof (IContract).FullName));
			Assert.IsNull (contract.QueryContract (typeof (ISponsor).AssemblyQualifiedName));
			Assert.Throws<ArgumentNullException> (() => contract.QueryContract (null));
		}

		[Test]
		public void Renewal ()
		{
			TestContract contract = new TestContract ();
			RemotingServices.Marshal (contract);
			try {
				ILease lease = (ILease) RemotingServices.GetLifetimeService (contract);
				Assert.AreEqual (TimeSpan.Zero, contract.Renewal (lease));
				int token = contract.AcquireLifetimeToken ();
				Assert.AreEqual (lease.InitialLeaseTime, contract.Renewal (lease));
				contract.RevokeLifetimeToken (token);
				Assert.AreEqual (TimeSpan.Zero, contract.Renewal (lease));
				Assert.Throws<ArgumentNullException> (() => contract.Renewal (null));
			} finally {
				RemotingServices.Disconnect (contract);
			}
		}

		[Test]
		public void Handle ()
		{
			TestContract contract = new TestContract ();
			ContractHandle handle = new ContractHandle (contract);
			Assert.AreSame (contract, handle.Contract);
			handle.Dispose ();
			handle.Dispose ();
			Assert.AreEqual (1, contract.Revoked);
			Assert.IsNull (handle.Contract);
			Assert.Throws<ArgumentNullException> (() => new ContractHandle (null));
		}

		[Test]
		public void DomainWithoutOwner ()
		{
			Assert.IsNull (ContractHandle.AppDomainOwner (AppDomain.CurrentDomain));
			Assert.IsFalse (ContractHandle.ContractOwnsAppDomain (new TestContract (), AppDomain.CurrentDomain));
		}
	}
}
