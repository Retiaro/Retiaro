//
// Copyright (C) 2026 Retiaro contributors
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//

using System;
using System.Threading;
using System.Transactions;

using NUnit.Framework;

namespace MonoTests.System.Transactions
{
	[TestFixture]
	public class DependentTransactionTest
	{
		class Volatile : IEnlistmentNotification
		{
			public string Calls = "";

			public void Prepare (PreparingEnlistment enlistment)
			{
				Calls += "P";
				enlistment.Prepared ();
			}

			public void Commit (Enlistment enlistment)
			{
				Calls += "C";
				enlistment.Done ();
			}

			public void Rollback (Enlistment enlistment)
			{
				Calls += "R";
				enlistment.Done ();
			}

			public void InDoubt (Enlistment enlistment)
			{
				enlistment.Done ();
			}
		}

		[TestCase (DependentCloneOption.BlockCommitUntilComplete)]
		[TestCase (DependentCloneOption.RollbackIfNotComplete)]
		public void CompleteThenCommit (DependentCloneOption option)
		{
			var resource = new Volatile ();
			var transaction = new CommittableTransaction ();
			DependentTransaction dependent = transaction.DependentClone (option);
			dependent.EnlistVolatile (resource, EnlistmentOptions.None);
			dependent.Complete ();
			Assert.Throws<InvalidOperationException> (dependent.Complete, "#1");
			Assert.Throws<InvalidOperationException> (() => dependent.EnlistVolatile (resource, EnlistmentOptions.None), "#2");
			transaction.Commit ();
			Assert.AreEqual ("PC", resource.Calls, "#3");
			Assert.AreEqual (TransactionStatus.Committed, dependent.TransactionInformation.Status, "#4");
			Assert.Throws<InvalidOperationException> (() => transaction.DependentClone (option), "#5");
		}

		[Test]
		public void CommitWaitsForDependent ()
		{
			var done = new ManualResetEvent (false);
			var transaction = new CommittableTransaction ();
			DependentTransaction dependent = transaction.DependentClone (DependentCloneOption.BlockCommitUntilComplete);
			IAsyncResult result = transaction.BeginCommit (r => done.Set (), 5);
			Assert.IsFalse (done.WaitOne (200), "#1");
			dependent.Complete ();
			Assert.IsTrue (done.WaitOne (10000), "#2");
			transaction.EndCommit (result);
			Assert.AreEqual (TransactionStatus.Committed, transaction.TransactionInformation.Status, "#3");
		}

		[Test]
		public void CommitTimeout ()
		{
			var transaction = new CommittableTransaction (TimeSpan.FromMilliseconds (300));
			transaction.DependentClone (DependentCloneOption.BlockCommitUntilComplete);
			var error = Assert.Throws<TransactionAbortedException> (transaction.Commit, "#1");
			Assert.IsTrue (error.InnerException is TimeoutException, "#2");
		}

		[Test]
		public void RollbackIfNotComplete ()
		{
			var transaction = new CommittableTransaction ();
			DependentTransaction dependent = transaction.DependentClone (DependentCloneOption.RollbackIfNotComplete);
			Assert.Throws<TransactionAbortedException> (transaction.Commit, "#1");
			Assert.AreEqual (TransactionStatus.Aborted, dependent.TransactionInformation.Status, "#2");
			dependent.Complete ();
		}

		[Test]
		public void RollbackOfClones ()
		{
			var reason = new Exception ("reason");
			var transaction = new CommittableTransaction ();
			transaction.DependentClone (DependentCloneOption.BlockCommitUntilComplete).Rollback (reason);
			var error = Assert.Throws<TransactionAbortedException> (transaction.Commit, "#1");
			Assert.AreSame (reason, error.InnerException, "#2");
			Assert.Throws<TransactionAbortedException> (() => transaction.DependentClone (DependentCloneOption.RollbackIfNotComplete), "#3");

			transaction = new CommittableTransaction ();
			transaction.Clone ().Rollback ();
			Assert.Throws<TransactionAbortedException> (transaction.Commit, "#4");
		}

		[Test]
		public void DisposeOfClones ()
		{
			var transaction = new CommittableTransaction ();
			transaction.Clone ().Dispose ();
			DependentTransaction dependent = transaction.DependentClone (DependentCloneOption.BlockCommitUntilComplete);
			dependent.Complete ();
			dependent.Dispose ();
			Assert.AreEqual (TransactionStatus.Active, transaction.TransactionInformation.Status, "#1");
			Assert.Throws<ObjectDisposedException> (dependent.Complete, "#2");
			transaction.Commit ();
		}

		[Test]
		public void InvalidOption ()
		{
			Assert.Throws<ArgumentOutOfRangeException> (() => new CommittableTransaction ().DependentClone ((DependentCloneOption) 7));
		}

		class Resource : IEnlistmentNotification
		{
			public int Prepared, Committed, RolledBack;
			public Action OnPrepare, OnRollback;

			public void Prepare (PreparingEnlistment enlistment)
			{
				Interlocked.Increment (ref Prepared);
				if (OnPrepare != null)
					OnPrepare ();
				enlistment.Prepared ();
			}

			public void Commit (Enlistment enlistment)
			{
				Interlocked.Increment (ref Committed);
				enlistment.Done ();
			}

			public void Rollback (Enlistment enlistment)
			{
				Interlocked.Increment (ref RolledBack);
				if (OnRollback != null)
					OnRollback ();
				enlistment.Done ();
			}

			public void InDoubt (Enlistment enlistment)
			{
				enlistment.Done ();
			}
		}

		static void RunTogether (int count, Action<int> action)
		{
			var threads = new Thread [count];
			using (var barrier = new Barrier (count)) {
				for (int i = 0; i < count; i++) {
					int index = i;
					threads [i] = new Thread (() => { barrier.SignalAndWait (); action (index); });
					threads [i].Start ();
				}
				foreach (Thread thread in threads)
					thread.Join ();
			}
		}

		[Test]
		public void EnlistAfterTheEnd ()
		{
			var transaction = new CommittableTransaction ();
			var dependent = transaction.DependentClone (DependentCloneOption.BlockCommitUntilComplete);
			transaction.Rollback ();
			Assert.Throws<TransactionException> (() => transaction.EnlistVolatile (new Resource (), EnlistmentOptions.None), "#1");
			Assert.Throws<TransactionException> (() => dependent.EnlistVolatile (new Resource (), EnlistmentOptions.None), "#2");

			transaction = new CommittableTransaction ();
			var clone = transaction.Clone ();
			transaction.Commit ();
			Assert.Throws<InvalidOperationException> (() => transaction.EnlistVolatile (new Resource (), EnlistmentOptions.None), "#3");
			Assert.Throws<TransactionException> (() => clone.EnlistVolatile (new Resource (), EnlistmentOptions.None), "#4");
			Assert.Throws<InvalidOperationException> (() => transaction.Clone (), "#5");
		}

		[Test]
		public void RollbackOnce ()
		{
			var transaction = new CommittableTransaction ();
			var dependent = transaction.DependentClone (DependentCloneOption.BlockCommitUntilComplete);
			var resource = new Resource ();
			int completed = 0;
			var status = TransactionStatus.Active;
			resource.OnRollback = () => status = transaction.TransactionInformation.Status;
			transaction.EnlistVolatile (resource, EnlistmentOptions.None);
			transaction.TransactionCompleted += (s, e) => completed++;
			dependent.Rollback ();
			transaction.Rollback ();
			Assert.AreEqual (TransactionStatus.Aborted, status, "#1");
			Assert.AreEqual (1, resource.RolledBack, "#2");
			Assert.AreEqual (1, completed, "#3");
			transaction.TransactionCompleted += (s, e) => completed++;
			Assert.AreEqual (2, completed, "#4");
		}

		[Test]
		public void DisposedClone ()
		{
			var transaction = new CommittableTransaction ();
			var clone = transaction.Clone ();
			clone.Dispose ();
			Assert.Throws<ObjectDisposedException> (clone.Rollback, "#1");
			Assert.Throws<ObjectDisposedException> (() => clone.Clone (), "#2");
			Assert.Throws<ObjectDisposedException> (() => clone.EnlistVolatile (new Resource (), EnlistmentOptions.None), "#3");
			transaction.Commit ();
			Assert.AreEqual (TransactionStatus.Committed, transaction.TransactionInformation.Status, "#4");
		}

		[Test]
		public void VeryLongTimeout ()
		{
			var transaction = new CommittableTransaction (TimeSpan.MaxValue);
			var dependent = transaction.DependentClone (DependentCloneOption.BlockCommitUntilComplete);
			var thread = new Thread (() => { Thread.Sleep (100); dependent.Complete (); });
			thread.Start ();
			transaction.Commit ();
			thread.Join ();
			Assert.AreEqual (TransactionStatus.Committed, transaction.TransactionInformation.Status);
		}

		[Test]
		public void ScopeOnDependentCloneKeepsTheOuterScope ()
		{
			using (var outer = new TransactionScope ()) {
				var dependent = Transaction.Current.DependentClone (DependentCloneOption.BlockCommitUntilComplete);
				using (var inner = new TransactionScope (dependent))
					inner.Complete ();
				dependent.Complete ();
				outer.Complete ();
				Assert.Throws<InvalidOperationException> (() => { var current = Transaction.Current; });
			}
		}

		[Test]
		public void CompleteFromManyThreads ()
		{
			int succeeded = 0;
			for (int i = 0; i < 50; i++) {
				var transaction = new CommittableTransaction ();
				var dependent = transaction.DependentClone (DependentCloneOption.BlockCommitUntilComplete);
				RunTogether (4, index => {
					try {
						dependent.Complete ();
						Interlocked.Increment (ref succeeded);
					} catch (InvalidOperationException) {
					}
				});
				transaction.Commit ();
			}
			Assert.AreEqual (50, succeeded);
		}

		[Test]
		public void EnlistFromManyThreads ()
		{
			for (int i = 0; i < 20; i++) {
				var transaction = new CommittableTransaction ();
				var dependents = new DependentTransaction [8];
				var resources = new Resource [8, 10];
				for (int j = 0; j < dependents.Length; j++)
					dependents [j] = transaction.DependentClone (DependentCloneOption.BlockCommitUntilComplete);
				RunTogether (dependents.Length, index => {
					for (int j = 0; j < 10; j++) {
						resources [index, j] = new Resource ();
						dependents [index].EnlistVolatile (resources [index, j], EnlistmentOptions.None);
					}
					dependents [index].Complete ();
				});
				transaction.Commit ();
				foreach (Resource resource in resources) {
					Assert.AreEqual (1, resource.Prepared, "#1");
					Assert.AreEqual (1, resource.Committed, "#2");
				}
			}
		}

		[Test]
		public void RollbackFromManyThreads ()
		{
			for (int i = 0; i < 50; i++) {
				var transaction = new CommittableTransaction ();
				var resource = new Resource ();
				int completed = 0;
				transaction.TransactionCompleted += (s, e) => Interlocked.Increment (ref completed);
				transaction.EnlistVolatile (resource, EnlistmentOptions.None);
				var clones = new Transaction [4];
				for (int j = 0; j < clones.Length; j++)
					clones [j] = transaction.Clone ();
				RunTogether (clones.Length, index => clones [index].Rollback ());
				Assert.AreEqual (1, resource.RolledBack, "#1");
				Assert.AreEqual (1, completed, "#2");
			}
		}

		[Test]
		public void EnlistDuringPrepare ()
		{
			var transaction = new CommittableTransaction ();
			var clone = transaction.Clone ();
			var first = new Resource ();
			var second = new Resource ();
			first.OnPrepare = () => clone.EnlistVolatile (second, EnlistmentOptions.EnlistDuringPrepareRequired);
			transaction.EnlistVolatile (first, EnlistmentOptions.EnlistDuringPrepareRequired);
			transaction.Commit ();
			Assert.AreEqual (1, second.Prepared, "#1");
			Assert.AreEqual (1, second.Committed, "#2");
		}
	}
}
