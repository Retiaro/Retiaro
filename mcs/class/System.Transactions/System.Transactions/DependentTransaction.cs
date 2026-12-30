//
// DependentTransaction.cs
//
// Author:
//	Atsushi Enomoto  <atsushi@ximian.com>
//
// (C)2005 Novell Inc,
//

using System.Runtime.Serialization;

namespace System.Transactions
{
	[Serializable]
	public sealed class DependentTransaction : Transaction, ISerializable
	{
		readonly DependentCloneOption option;
		bool completed;

		internal DependentTransaction (Transaction parent,
			DependentCloneOption option)
			: base (parent)
		{
			this.option = option;
		}

		internal bool Completed {
			get { return completed; }
		}

		public void Complete ()
		{
			EnsureNotDisposed ();
			lock (StateLock) {
				EnsureNotComplete ();
				completed = true;
				DependentCompleted (option);
			}
		}

		internal override void EnsureNotComplete ()
		{
			if (completed)
				throw new InvalidOperationException (AlreadyComplete);
		}

		void ISerializable.GetObjectData (SerializationInfo info,
			StreamingContext context)
		{
			completed = info.GetBoolean ("completed");
		}
	}
}

