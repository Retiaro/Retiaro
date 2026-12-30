//
// OverlappedTest.cs
//
// Copyright (C) 2026 Retiaro contributors
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//

#if !MOBILE

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Remoting.Messaging;
using System.Security;
using System.Threading;
using System.Threading.Tasks;

using NUnit.Framework;

namespace MonoTests.System.Threading
{
	[TestFixture]
	public unsafe class OverlappedTest
	{
		[Test]
		public void QueueNativeOverlapped ()
		{
			var done = new ManualResetEvent (false);
			var overlapped = new Overlapped (3, 4, IntPtr.Zero, null);
			uint error = 1, bytes = 1;
			bool same = false, pool = false;
			NativeOverlapped* native = null;
			IOCompletionCallback callback = (e, b, p) => {
				error = e;
				bytes = b;
				same = p == native && Overlapped.Unpack (p) == overlapped;
				pool = Thread.CurrentThread.IsThreadPoolThread;
				done.Set ();
			};
			native = overlapped.Pack (callback, null);
			try {
				Assert.IsTrue (ThreadPool.UnsafeQueueNativeOverlapped (native), "#1");
				Assert.IsTrue (done.WaitOne (10000), "#2");
			} finally {
				Overlapped.Free (native);
			}
			Assert.AreEqual (0, error, "#3");
			Assert.AreEqual (0, bytes, "#4");
			Assert.IsTrue (same, "#5");
			Assert.IsTrue (pool, "#6");
		}

		[Test]
		public void QueueManyTimes ()
		{
			var done = new CountdownEvent (100);
			NativeOverlapped* native = new Overlapped ().UnsafePack ((e, b, p) => done.Signal (), null);
			for (int i = 0; i < 100; i++)
				ThreadPool.UnsafeQueueNativeOverlapped (native);
			Assert.IsTrue (done.Wait (10000));
			Overlapped.Free (native);
		}

		static object CallContextInCallback (bool flow)
		{
			object value = null;
			var done = new ManualResetEvent (false);
			IOCompletionCallback callback = (e, b, p) => {
				value = CallContext.LogicalGetData ("OverlappedTest");
				done.Set ();
			};
			CallContext.LogicalSetData ("OverlappedTest", "x");
			var overlapped = new Overlapped ();
			NativeOverlapped* native = flow ? overlapped.Pack (callback, null) : overlapped.UnsafePack (callback, null);
			CallContext.FreeNamedDataSlot ("OverlappedTest");
			ThreadPool.UnsafeQueueNativeOverlapped (native);
			Assert.IsTrue (done.WaitOne (10000));
			Overlapped.Free (native);
			return value;
		}

		[Test]
		public void ExecutionContextFlow ()
		{
			Assert.AreEqual ("x", CallContextInCallback (true), "#1");
			Assert.IsNull (CallContextInCallback (false), "#2");
		}

		[Test]
		public void UnpackReturnsSameObject ()
		{
			IAsyncResult result = Task.FromResult (1);
			var overlapped = new Overlapped (1, 2, (IntPtr) 7, result);
			NativeOverlapped* native = overlapped.UnsafePack (null, null);
			try {
				Assert.AreEqual (1, native->OffsetLow, "#1");
				Assert.AreEqual (2, native->OffsetHigh, "#2");
				Assert.AreEqual ((IntPtr) 7, native->EventHandle, "#3");
				native->OffsetLow = 9;
				Overlapped unpacked = Overlapped.Unpack (native);
				Assert.AreSame (overlapped, unpacked, "#4");
				Assert.AreEqual (9, unpacked.OffsetLow, "#5");
				Assert.AreSame (result, unpacked.AsyncResult, "#6");
				Assert.AreEqual ((IntPtr) 7, unpacked.EventHandleIntPtr, "#7");
				overlapped.OffsetHigh = 11;
				Assert.AreEqual (11, native->OffsetHigh, "#8");
			} finally {
				Overlapped.Free (native);
			}
		}

		[Test]
		public void PackTwice ()
		{
			var overlapped = new Overlapped ();
			NativeOverlapped* native = overlapped.UnsafePack (null, null);
			try {
				overlapped.Pack (null, null);
				Assert.Fail ();
			} catch (InvalidOperationException) {
			} finally {
				Overlapped.Free (native);
			}
		}

		[MethodImpl (MethodImplOptions.NoInlining)]
		static NativeOverlapped*[] PackArrays (IntPtr[] addresses)
		{
			var packed = new NativeOverlapped* [addresses.Length / 2];
			for (int i = 0; i < packed.Length; i++) {
				var first = new byte [16];
				var second = new int [4];
				first [3] = 9;
				second [3] = i;
				packed [i] = new Overlapped ().UnsafePack (null, new object[] { first, second });
				addresses [2 * i] = Marshal.UnsafeAddrOfPinnedArrayElement (first, 3);
				addresses [2 * i + 1] = Marshal.UnsafeAddrOfPinnedArrayElement (second, 3);
			}
			return packed;
		}

		[Test]
		public void UserDataIsPinned ()
		{
			var addresses = new IntPtr [400];
			NativeOverlapped*[] packed = null;
			var thread = new Thread (() => packed = PackArrays (addresses));
			thread.Start ();
			thread.Join ();
			for (int i = 0; i < 5; i++) {
				for (int j = 0; j < 100000; j++)
					GC.KeepAlive (new byte [16 + j % 32]);
				GC.Collect ();
			}
			for (int i = 0; i < packed.Length; i++) {
				Assert.AreEqual (9, Marshal.ReadByte (addresses [2 * i]), "#1");
				Assert.AreEqual (i, Marshal.ReadInt32 (addresses [2 * i + 1]), "#2");
				Overlapped.Free (packed [i]);
			}
		}

		[Test]
		public void NullPointer ()
		{
			Assert.Throws<ArgumentNullException> (() => Overlapped.Free (null), "#1");
			Assert.Throws<ArgumentNullException> (() => Overlapped.Unpack (null), "#2");
		}

		[Test]
		public void SecurityContextCapture ()
		{
			Assert.IsFalse (SecurityManager.CurrentThreadRequiresSecurityContextCapture ());
		}
	}
}

#endif
