//
// Copyright (C) 2026 Retiaro contributors
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//

using System;
using System.Diagnostics;
using System.Diagnostics.Eventing;

using NUnit.Framework;

namespace MonoTests.System.Diagnostics.Eventing
{
	[TestFixture]
	public class EventProviderTest
	{
		static readonly Guid id = new Guid ("6a8c1f3e-52d1-4c50-9a63-8b1f6f8e2a02");

		[Test]
		public void Descriptor ()
		{
			var descriptor = new EventDescriptor (300, 1, 2, 3, 4, 5, 6);
			Assert.AreEqual (300, descriptor.EventId, "#1");
			Assert.AreEqual (6, descriptor.Keywords, "#2");
			Assert.IsTrue (descriptor.Equals (new EventDescriptor (300, 1, 2, 3, 4, 5, 6)), "#3");
			Assert.Throws<ArgumentOutOfRangeException> (() => new EventDescriptor (-1, 0, 0, 0, 0, 0, 0), "#4");
			Assert.Throws<ArgumentOutOfRangeException> (() => new EventDescriptor (70000, 0, 0, 0, 0, 0, 0), "#5");
			Assert.Throws<ArgumentOutOfRangeException> (() => new EventDescriptor (1, 0, 0, 0, 0, -1, 0), "#6");
		}

		[Test]
		public void WriteWithoutListener ()
		{
			using (var provider = new EventProvider (id)) {
				var descriptor = new EventDescriptor (1, 0, 0, 4, 0, 0, 0);
				Assert.IsFalse (provider.IsEnabled (), "#1");
				Assert.IsTrue (provider.WriteEvent (ref descriptor, "a", 1), "#2");
				Assert.IsTrue (provider.WriteMessageEvent ("message"), "#3");
			}
		}

		[Test]
		public void ActivityId ()
		{
			Guid first = EventProvider.CreateActivityId ();
			Assert.AreNotEqual (Guid.Empty, first, "#1");
			Assert.AreNotEqual (first, EventProvider.CreateActivityId (), "#2");
			Guid previous = Trace.CorrelationManager.ActivityId;
			try {
				EventProvider.SetActivityId (ref first);
				Assert.AreEqual (first, Trace.CorrelationManager.ActivityId, "#3");
			} finally {
				Trace.CorrelationManager.ActivityId = previous;
			}
		}

		[Test]
		public void ListenerDelimiter ()
		{
			using (var listener = new EventProviderTraceListener (id.ToString (), "name", "::")) {
				Assert.AreEqual ("::", listener.Delimiter, "#1");
				Assert.AreEqual ("name", listener.Name, "#2");
				Assert.IsTrue (listener.IsThreadSafe, "#3");
			}
			var error = Assert.Throws<ArgumentException> (() => new EventProviderTraceListener (id.ToString (), "name", ""), "#4");
			Assert.AreEqual ("Delimiter cannot be an empty string.", error.Message, "#5");
		}
	}
}
