/*
 * A reference stored in a native integer and read back. The object must still be found while the garbage
 * collector runs.
 */
using System;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Threading;

class Test
{
	delegate IntPtr ToAddress (object obj);
	delegate object ToObject (IntPtr address);

	static ToAddress toAddress;
	static ToObject toObject;
	static volatile bool stop;
	static int errors;

	static Delegate Create (Type ret, Type arg, Type type)
	{
		var method = new DynamicMethod ("convert", ret, new [] { arg }, typeof (Test).Module, true);
		var il = method.GetILGenerator ();
		il.Emit (OpCodes.Ldarg_0);
		il.Emit (OpCodes.Ret);
		return method.CreateDelegate (type);
	}

	static void Run ()
	{
		var objects = new object [4096];

		for (int i = 0; !stop; i = (i + 1) & 0xffffff) {
			/* Some of them are in the large object space */
			objects [i % objects.Length] = new byte [i % 9 == 0 ? 9000 + i % 5000 : i % 300];
			if ((i & 0xffff) == 0)
				GC.Collect ();
			var obj = objects [(int) (i * 7919L % objects.Length)];
			if (obj == null)
				continue;
			var handle = GCHandle.Alloc (obj, GCHandleType.Pinned);
			if (toObject (toAddress (obj)) != obj)
				Interlocked.Increment (ref errors);
			handle.Free ();
		}
	}

	static int Main ()
	{
		toAddress = (ToAddress) Create (typeof (IntPtr), typeof (object), typeof (ToAddress));
		toObject = (ToObject) Create (typeof (object), typeof (IntPtr), typeof (ToObject));

		var threads = new Thread [6];
		for (int i = 0; i < threads.Length; ++i) {
			threads [i] = new Thread (Run);
			threads [i].Start ();
		}
		Thread.Sleep (3000);
		stop = true;
		foreach (var thread in threads)
			thread.Join ();
		return errors == 0 ? 0 : 1;
	}
}
