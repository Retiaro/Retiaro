//
// ComDispatchTest.cs - late-bound calls on COM objects
//
// Authors:
//   Piery Garot <piery@garot.net>
//

#if !MOBILE
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using MonoTests.Helpers;
using NUnit.Framework;

namespace MonoTests.System.Runtime.InteropServices
{
	[TestFixture]
	public class ComDispatchTest
	{
		DispatchObject com;

		[SetUp]
		public void SetUp ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("COM needs Windows.");
			com = new DispatchObject ();
		}

		[TearDown]
		public void TearDown ()
		{
			if (com != null)
				com.Release ();
		}

		object Call (string name, BindingFlags flags, params object[] args)
		{
			return com.Object.GetType ().InvokeMember (name, flags, null, com.Object, args);
		}

		[Test]
		public void InvokeMember_Method ()
		{
			Assert.IsTrue (com.Object.GetType ().IsCOMObject, "#1");
			Assert.AreEqual (5, Call ("Echo", BindingFlags.InvokeMethod, 5), "#2");
			Assert.AreEqual ("1:1(3)", com.TakeLog (), "#3");
			Assert.AreEqual ("x", Call ("echo", BindingFlags.InvokeMethod | BindingFlags.GetProperty, "x", 2.5, null), "#4");
			Assert.AreEqual ("1:3(0,5,8)", com.TakeLog (), "#5");
			Assert.IsNull (Call ("Echo", BindingFlags.InvokeMethod | BindingFlags.IgnoreReturn, 5), "#6");
			Assert.AreEqual ("1:1(3)-", com.TakeLog (), "#7");
			Assert.AreEqual (6, Call ("", BindingFlags.GetProperty, 6), "#8");
			Assert.AreEqual ("0:2(3)", com.TakeLog (), "#9");
			Assert.AreEqual (7, Call ("[DISPID=1]", BindingFlags.InvokeMethod, 7), "#10");
			Assert.AreEqual ("1:1(3)", com.TakeLog (), "#11");
		}

		[Test]
		public void InvokeMember_Property ()
		{
			Call ("Prop", BindingFlags.SetProperty, 5);
			Assert.AreEqual ("2:c([-3]3)", com.TakeLog (), "#1");
			Assert.AreEqual (5, Call ("Prop", BindingFlags.GetProperty), "#2");
			Assert.AreEqual ("2:2()", com.TakeLog (), "#3");
			Call ("Prop", BindingFlags.PutDispProperty, "x");
			Assert.AreEqual ("2:4([-3]8)", com.TakeLog (), "#4");
			Call ("Prop", BindingFlags.PutRefDispProperty, com.Object);
			Assert.AreEqual ("2:8([-3]9)", com.TakeLog (), "#5");
		}

		[Test]
		public void InvokeMember_NamedArguments ()
		{
			Type t = com.Object.GetType ();
			t.InvokeMember ("Echo", BindingFlags.InvokeMethod, null, com.Object, new object [] { "b", 1, 2.5 }, null, null, new string [] { "b" });
			Assert.AreEqual ("1:1([1]8,5,3)", com.TakeLog (), "#1");
			t.InvokeMember ("Prop", BindingFlags.PutDispProperty, null, com.Object, new object [] { "a", 1, 2.5 }, null, null, new string [] { "a" });
			Assert.AreEqual ("2:4([-3]5,[0]8,3)", com.TakeLog (), "#2");
			try {
				t.InvokeMember ("", BindingFlags.InvokeMethod, null, com.Object, new object [] { 1 }, null, null, new string [] { "a" });
				Assert.Fail ("#3");
			} catch (NotSupportedException) {
			}
		}

		[Test]
		public void InvokeMember_ByRef ()
		{
			var args = new object [] { 1 };
			var modifier = new ParameterModifier (1);
			modifier [0] = true;
			com.Object.GetType ().InvokeMember ("ByRef", BindingFlags.InvokeMethod, null, com.Object, args, new [] { modifier }, null, null);
			Assert.AreEqual ("3:1(4003)", com.TakeLog (), "#1");
			Assert.AreEqual (101, args [0], "#2");

			args [0] = 1;
			Call ("ByRef", BindingFlags.InvokeMethod, args);
			Assert.AreEqual ("3:1(3)", com.TakeLog (), "#3");
			Assert.AreEqual (1, args [0], "#4");
		}

		struct Pair { public int A, B; }

		[Test]
		public void InvokeMember_Conversions ()
		{
			Assert.AreEqual (5, Call ("Echo", BindingFlags.InvokeMethod, (IntPtr) 5), "#1");
			Assert.AreEqual (5u, Call ("Echo", BindingFlags.InvokeMethod, (UIntPtr) 5), "#2");
			Assert.AreEqual ("1:1(16) 1:1(17)", com.TakeLog (), "#3");
			Assert.AreEqual (1.5m, Call ("Echo", BindingFlags.InvokeMethod, new CurrencyWrapper (1.5m)), "#4");
			Assert.AreEqual ("1:1(6)", com.TakeLog (), "#5");
			foreach (object value in new object [] { new Pair (), TimeSpan.Zero, new VariantWrapper (5) }) {
				try {
					Call ("Echo", BindingFlags.InvokeMethod, value);
					Assert.Fail ("#6 " + value.GetType ());
				} catch (ArgumentException) {
				}
			}
		}

		[Test]
		public void InvokeMember_Errors ()
		{
			try {
				Call ("Missing", BindingFlags.InvokeMethod);
				Assert.Fail ("#1");
			} catch (COMException e) {
				Assert.AreEqual (unchecked ((int) 0x80020006), e.ErrorCode, "#2");
			}

			try {
				Call ("Fail", BindingFlags.InvokeMethod);
				Assert.Fail ("#3");
			} catch (TargetInvocationException e) {
				var inner = (COMException) e.InnerException;
				Assert.AreEqual (unchecked ((int) 0x800A0BAD), inner.ErrorCode, "#4");
				Assert.AreEqual ("The text", inner.Message, "#5");
				Assert.AreEqual ("The source", inner.Source, "#6");
				Assert.AreEqual ("help.chm#7", inner.HelpLink, "#7");
			}

			try {
				typeof (int).InvokeMember ("Echo", BindingFlags.InvokeMethod, null, com.Object, new object [] { 1 });
				Assert.Fail ("#8");
			} catch (TargetException) {
			}
		}

		[Test]
		[Category ("NotDotNet")] // .NET Framework returns null
		public void InvokeMember_ByRefDecimal ()
		{
			var args = new object [] { 1.5m };
			var modifier = new ParameterModifier (1);
			modifier [0] = true;
			com.Object.GetType ().InvokeMember ("ByRef", BindingFlags.InvokeMethod, null, com.Object, args, new [] { modifier }, null, null);
			Assert.AreEqual ("3:1(400e)", com.TakeLog (), "#1");
			Assert.AreEqual (2.5m, args [0], "#2");
		}

		[Test]
		public void ReleasedArgument ()
		{
			var released = new DispatchObject ();
			released.Release ();
			try {
				Call ("Echo", BindingFlags.InvokeMethod, released.Object);
				Assert.Fail ("#1");
			} catch (InvalidComObjectException) {
			}
			Assert.AreEqual ("", com.TakeLog (), "#2");
		}

		[Test]
		public void ReleaseUnused ()
		{
			var unused = new DispatchObject ();
			Assert.AreNotEqual (1, unused.References, "#1");
			Assert.AreEqual (0, Marshal.FinalReleaseComObject (unused.Object), "#2");
			Assert.AreEqual (1, unused.References, "#3");
			try {
				unused.Object.GetType ().InvokeMember ("Echo", BindingFlags.InvokeMethod, null, unused.Object, null);
				Assert.Fail ("#4");
			} catch (InvalidComObjectException) {
			}
		}

		[ComImport, Guid ("5E2C1A3B-0D7B-4B0B-9C0C-6C1C5D0E7F21")]
		class ImportedClass
		{
		}

		[Test]
		public void CastToImportedClass ()
		{
			object o = com.Object;
			Assert.IsFalse (o is ImportedClass, "#1");
			Assert.IsNull (o as ImportedClass, "#2");
			Assert.IsFalse (typeof (ImportedClass).IsInstanceOfType (o), "#3");
			Assert.Throws<InvalidCastException> (() => GC.KeepAlive ((ImportedClass) o), "#4");
		}

		[ComImport, Guid ("00020400-0000-0000-C000-000000000046"), InterfaceType (ComInterfaceType.InterfaceIsIUnknown)]
		interface IDispatchTypeInfo
		{
			int GetTypeInfoCount ();
			ITypeInfo GetTypeInfo (int index, int lcid);
		}

		[Test]
		public void TypeInfoNames ()
		{
			var dictionary = (IDispatchTypeInfo) Activator.CreateInstance (Type.GetTypeFromProgID ("Scripting.Dictionary", true));
			var names = new string [3];
			int count;
			dictionary.GetTypeInfo (0, 0).GetNames (1, names, names.Length, out count);
			Assert.AreEqual (3, count, "#1");
			Assert.AreEqual ("Add", names [0], "#2");
			Assert.AreEqual ("Key", names [1], "#3");
			Assert.AreEqual ("Item", names [2], "#4");

			names = new [] { "a", "b", "c", "d" };
			dictionary.GetTypeInfo (0, 0).GetNames (1, names, names.Length, out count);
			Assert.AreEqual ("Item", names [2], "#5");
			Assert.IsNull (names [3], "#6");
		}

		class Data : IDisposable
		{
			public bool Disposed;
			public void Dispose () { Disposed = true; }
		}

		[Test]
		public void ComObjectData ()
		{
			var data = new Data ();
			Assert.IsNull (Marshal.GetComObjectData (com.Object, "key"), "#1");
			Assert.IsTrue (Marshal.SetComObjectData (com.Object, "key", data), "#2");
			Assert.IsFalse (Marshal.SetComObjectData (com.Object, "key", new Data ()), "#3");
			Assert.AreSame (data, Marshal.GetComObjectData (com.Object, "key"), "#4");
			Marshal.FinalReleaseComObject (com.Object);
			Assert.IsTrue (data.Disposed, "#5");
		}

		[ComVisible (true), Guid ("5a1b8b0c-3c0e-4a55-8a0f-0d2f0f6a7e01"), InterfaceType (ComInterfaceType.InterfaceIsIUnknown)]
		public interface IDates
		{
			DateTime Echo (DateTime value);
			void AddDay (ref DateTime value);
			void Get (out DateTime value);
		}

		[ComVisible (true), ClassInterface (ClassInterfaceType.None)]
		public class Dates : IDates
		{
			public DateTime Echo (DateTime value) { return value; }
			public void AddDay (ref DateTime value) { value = value.AddDays (1); }
			public void Get (out DateTime value) { value = new DateTime (2000, 1, 2, 6, 0, 0); }
		}

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int EchoDelegate (IntPtr self, double value, out double result);
		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int RefDelegate (IntPtr self, ref double value);
		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int DateRefDelegate (IntPtr self, ref DateTime value);

		[Test]
		public void DateTimeInManagedObject ()
		{
			IntPtr itf = Marshal.GetComInterfaceForObject (new Dates (), typeof (IDates));
			try {
				IntPtr vtable = Marshal.ReadIntPtr (itf);
				var echo = (EchoDelegate) Marshal.GetDelegateForFunctionPointer (Marshal.ReadIntPtr (vtable, 3 * IntPtr.Size), typeof (EchoDelegate));
				var addDay = (RefDelegate) Marshal.GetDelegateForFunctionPointer (Marshal.ReadIntPtr (vtable, 4 * IntPtr.Size), typeof (RefDelegate));
				var get = (RefDelegate) Marshal.GetDelegateForFunctionPointer (Marshal.ReadIntPtr (vtable, 5 * IntPtr.Size), typeof (RefDelegate));
				double value;

				Assert.AreEqual (0, echo (itf, 45000.5, out value), "#1");
				Assert.AreEqual (45000.5, value, "#2");
				Assert.AreEqual (0, addDay (itf, ref value), "#3");
				Assert.AreEqual (45001.5, value, "#4");
				Assert.AreEqual (0, get (itf, ref value), "#5");
				Assert.AreEqual (36527.25, value, "#6");
				Assert.AreEqual (unchecked ((int) 0x80070057), echo (itf, 1e300, out value), "#7");
				var addDayDate = (DateRefDelegate) Marshal.GetDelegateForFunctionPointer (Marshal.ReadIntPtr (vtable, 4 * IntPtr.Size), typeof (DateRefDelegate));
				var date = new DateTime (2023, 3, 15, 12, 0, 0);
				Assert.AreEqual (0, addDayDate (itf, ref date), "#8");
				Assert.AreEqual (new DateTime (2023, 3, 16, 12, 0, 0), date, "#9");
			} finally {
				Marshal.Release (itf);
			}
		}
	}
}
#endif
