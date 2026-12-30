//
// Copyright (C) 2026 Retiaro contributors
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//

using System;
using System.Runtime.DurableInstancing;

using NUnit.Framework;

namespace MonoTests.System.Runtime.DurableInstancing
{
	[TestFixture]
	public class ExceptionMessageTest
	{
		static readonly Guid instance = new Guid ("11111111-1111-1111-1111-111111111111");
		static readonly Guid owner = new Guid ("22222222-2222-2222-2222-222222222222");

		[Test]
		public void DefaultMessage ()
		{
			Assert.AreEqual ("The execution of an InstancePersistenceCommand was interrupted because the instance owner registration has become invalid. This error indicates that the in-memory copy of all instances locked by this owner have become stale and should be discarded, along with the InstanceHandles. Typically, this error is best handled by restarting the host.",
				new InstanceOwnerException ().Message);
		}

		[Test]
		public void MessageWithArguments ()
		{
			string message = new InstanceLockedException (null, instance, owner, null).Message;
			Assert.IsTrue (message.Contains (instance.ToString ()), "#1 " + message);
			Assert.IsTrue (message.Contains (owner.ToString ()), "#2 " + message);
		}
	}
}
