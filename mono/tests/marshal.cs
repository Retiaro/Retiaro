//
// marshal.cs: tests for the System.Runtime.InteropServices.Marshal class
//

using System;
using System.Reflection;
using System.Runtime.InteropServices;

public class Tests {

	[AttributeUsage (AttributeTargets.Method)]
	sealed class MonoPInvokeCallbackAttribute : Attribute {
		public MonoPInvokeCallbackAttribute (Type t) {}
	}

	public static int Main (string[] args) {
		return TestDriver.RunTests (typeof (Tests), args);
	}

	public delegate int SimpleDelegate (int a);

	[MonoPInvokeCallback (typeof (SimpleDelegate))]
	public static int delegate_test (int a)
	{
		return a + 1;
	}

	[DllImport ("libtest", EntryPoint="mono_test_marshal_delegate")]
	public static extern int mono_test_marshal_delegate (IntPtr ptr);

	[DllImport ("libtest", EntryPoint="mono_test_marshal_return_delegate")]
	public static extern IntPtr mono_test_marshal_return_delegate (SimpleDelegate d);

	[DllImport ("libtest", EntryPoint="mono_test_marshal_return_delegate_2")]
	public static extern IntPtr mono_test_marshal_return_delegate_2 ();

	static int test_0_get_function_pointer_for_delegate () {
		IntPtr fnPtr = Marshal.GetFunctionPointerForDelegate (new SimpleDelegate (delegate_test));

		if (mono_test_marshal_delegate (fnPtr) != 3)
			return 1;

		return 0;
	}

	static int test_0_get_delegate_for_function_pointer () {
		IntPtr ptr = mono_test_marshal_return_delegate (new SimpleDelegate (delegate_test));

		SimpleDelegate d = (SimpleDelegate)Marshal.GetDelegateForFunctionPointer (ptr, typeof (SimpleDelegate));

		return d (5) == 6 ? 0 : 1;
	}

	/* Obtain a delegate from a native function pointer */
	static int test_0_get_delegate_for_ftnptr_native () {
		IntPtr ptr = mono_test_marshal_return_delegate_2 ();

		SimpleDelegate d = (SimpleDelegate)Marshal.GetDelegateForFunctionPointer (ptr, typeof (SimpleDelegate));

		return d (5) == 6 ? 0 : 1;
	}

	static int test_0_function_pointer_round_trip () {
		IntPtr ptr = Marshal.AllocCoTaskMem(256);

		SimpleDelegate d = (SimpleDelegate)Marshal.GetDelegateForFunctionPointer (ptr, typeof (SimpleDelegate));

		IntPtr round = Marshal.GetFunctionPointerForDelegate (d);

		Marshal.FreeCoTaskMem(ptr);

		return ptr == round ? 0 : 1;
	}

	class BaseWithDerivedField {
		public int a = 1;
		public DerivedFromBase b;
	}

	class DerivedFromBase : BaseWithDerivedField {
		public int c = 2;
	}

	[StructLayout (LayoutKind.Sequential)]
	struct StructWithBase {
		public int x;
		public BaseWithDerivedField o;
	}

	delegate void BaseWithDerivedFieldDelegate (BaseWithDerivedField a);

	static int test_0_base_with_derived_field_offsetof () {
		return (int) Marshal.OffsetOf (typeof (StructWithBase), "x");
	}

	static int test_0_base_with_derived_field_structure_to_ptr () {
		IntPtr p = Marshal.AllocHGlobal (256);
		try {
			Marshal.StructureToPtr (new StructWithBase { x = 5 }, p, false);
			return Marshal.ReadInt32 (p) == 5 ? 0 : 1;
		} finally {
			Marshal.FreeHGlobal (p);
		}
	}

	static int test_0_base_with_derived_field_delegate () {
		BaseWithDerivedFieldDelegate d = a => {};
		IntPtr p = Marshal.GetFunctionPointerForDelegate (d);
		GC.KeepAlive (d);
		return p != IntPtr.Zero ? 0 : 1;
	}

	[StructLayout (LayoutKind.Sequential)]
	class SelfReference {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public SelfReference b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	struct StructWithSelfReference {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public SelfReference b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	class RecursiveBase {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public RecursiveDerived b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	class RecursiveDerived : RecursiveBase {
		[MarshalAs (UnmanagedType.LPWStr)] public string d;
	}

	[StructLayout (LayoutKind.Sequential)]
	struct StructWithRecursiveBase {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public RecursiveBase b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	class Owner {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public Owned b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	class Owned {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public Owner b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	struct StructWithOwner {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public Owner b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	class Ring1 {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public Ring2 b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	class Ring2 {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public Ring3 b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	class Ring3 {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public Ring1 b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	struct StructWithRing {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public Ring1 b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	class OuterClass {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public InnerStruct b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	struct InnerStruct {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public OuterClass b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	struct StructWithOuterClass {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public OuterClass b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Auto)]
	class AutoOwner {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public AutoOwned b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Auto)]
	class AutoOwned {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public AutoOwner b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	struct StructWithAutoOwner {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public AutoOwner b;
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	[StructLayout (LayoutKind.Sequential)]
	class JaggedBase {
		public int a;
		public JaggedBaseOwned b;
	}

	[StructLayout (LayoutKind.Sequential)]
	class JaggedBaseOwned {
		[MarshalAs (UnmanagedType.ByValArray, SizeConst = 2)] public JaggedDerived[][] a;
	}

	[StructLayout (LayoutKind.Sequential)]
	class JaggedDerived : JaggedBase {
		public int c;
	}

	[StructLayout (LayoutKind.Sequential)]
	struct JaggedStruct {
		public int a;
		public JaggedStructOwned b;
	}

	[StructLayout (LayoutKind.Sequential)]
	class JaggedStructOwned {
		[MarshalAs (UnmanagedType.ByValArray, SizeConst = 2)] public JaggedOuterStruct[][] a;
	}

	[StructLayout (LayoutKind.Sequential)]
	struct JaggedOuterStruct {
		public JaggedStruct a;
		public int b;
	}

	static IntPtr AllocZeroed (int size) {
		IntPtr p = Marshal.AllocHGlobal (size);
		for (int i = 0; i < size; i++)
			Marshal.WriteByte (p, i, 0);
		return p;
	}

	static int CheckDestroyStructure (Type type, params int[] offsets) {
		IntPtr p = AllocZeroed (256);
		try {
			foreach (int offset in offsets)
				Marshal.WriteIntPtr (p, offset, Marshal.StringToCoTaskMemUni ("string"));
			Marshal.DestroyStructure (p, type);
			for (int i = 0; i < offsets.Length; i++)
				if (Marshal.ReadIntPtr (p, offsets [i]) != IntPtr.Zero)
					return i + 1;
			return 0;
		} finally {
			Marshal.FreeHGlobal (p);
		}
	}

	static int Offset (Type type, string field) {
		return (int) Marshal.OffsetOf (type, field);
	}

	static int test_0_recursive_size () {
		if (Marshal.SizeOf (typeof (StructWithSelfReference)) != 3 * IntPtr.Size)
			return 1;
		if (Marshal.SizeOf (typeof (StructWithRecursiveBase)) != 3 * IntPtr.Size)
			return 2;
		if (Marshal.SizeOf (typeof (Owner)) != 3 * IntPtr.Size)
			return 3;
		if (Marshal.SizeOf (typeof (StructWithOwner)) != 5 * IntPtr.Size)
			return 4;
		if (Marshal.SizeOf (typeof (StructWithOuterClass)) != 3 * IntPtr.Size)
			return 5;
		return 0;
	}

	static int test_0_recursive_jagged_array_base () {
		Marshal.DestroyStructure (AllocZeroed (256), typeof (JaggedBase));
		return 0;
	}

	static int test_0_recursive_jagged_array_struct () {
		Marshal.DestroyStructure (AllocZeroed (256), typeof (JaggedStruct));
		return 0;
	}

	static int test_0_destroy_structure_self_reference () {
		return CheckDestroyStructure (typeof (StructWithSelfReference), 0, Offset (typeof (StructWithSelfReference), "c"));
	}

	static int test_0_destroy_structure_recursive_base () {
		return CheckDestroyStructure (typeof (StructWithRecursiveBase), 0, Offset (typeof (StructWithRecursiveBase), "c"));
	}

	static int test_0_destroy_structure_recursive_struct () {
		return CheckDestroyStructure (typeof (StructWithOuterClass), 0, Offset (typeof (StructWithOuterClass), "c"));
	}

	static int test_0_destroy_structure_owner () {
		int b = Offset (typeof (StructWithOwner), "b");

		return CheckDestroyStructure (typeof (StructWithOwner), 0, b, b + Offset (typeof (Owner), "c"), Offset (typeof (StructWithOwner), "c"));
	}

	static int test_0_destroy_structure_ring () {
		return CheckDestroyStructure (typeof (StructWithRing), 0, Offset (typeof (StructWithRing), "b"), Offset (typeof (StructWithRing), "c"));
	}

	static int test_0_destroy_structure_auto_owner () {
		return CheckDestroyStructure (typeof (StructWithAutoOwner), 0);
	}

	static int test_0_structure_to_ptr_auto_owner () {
		IntPtr p = AllocZeroed (256);
		try {
			Marshal.StructureToPtr (new StructWithAutoOwner { a = "first" }, p, true);
			return Marshal.PtrToStringUni (Marshal.ReadIntPtr (p)) == "first" ? 0 : 1;
		} finally {
			Marshal.DestroyStructure (p, typeof (StructWithAutoOwner));
			Marshal.FreeHGlobal (p);
		}
	}

	static int CheckRoundTrip<T> (T value, Func<T, string> strings, string expected) {
		int size = Marshal.SizeOf (typeof (T));
		IntPtr p = Marshal.AllocHGlobal (256);
		try {
			for (int i = 0; i < 256; i++)
				Marshal.WriteByte (p, i, 0xcc);
			Marshal.StructureToPtr (value, p, false);
			Marshal.StructureToPtr (value, p, true);
			if (strings ((T) Marshal.PtrToStructure (p, typeof (T))) != expected)
				return 1;
			Marshal.DestroyStructure (p, typeof (T));
			for (int i = 0; i < size; i++)
				if (Marshal.ReadByte (p, i) != 0)
					return 2;
			for (int i = size; i < 256; i++)
				if (Marshal.ReadByte (p, i) != 0xcc)
					return 3;
			return 0;
		} finally {
			Marshal.FreeHGlobal (p);
		}
	}

	static int test_0_structure_to_ptr_self_reference () {
		return CheckRoundTrip (new StructWithSelfReference { a = "a", c = "c" }, s => s.a + (s.b == null) + s.c, "aTruec");
	}

	static int test_0_structure_to_ptr_recursive_base () {
		return CheckRoundTrip (new StructWithRecursiveBase { a = "a", c = "c" }, s => s.a + (s.b == null) + s.c, "aTruec");
	}

	static int test_0_structure_to_ptr_recursive_struct () {
		return CheckRoundTrip (new StructWithOuterClass { a = "a", c = "c" }, s => s.a + (s.b == null) + s.c, "aTruec");
	}

	static int test_0_structure_to_ptr_owner () {
		return CheckRoundTrip (new Owner { a = "a", c = "c" }, s => s.a + (s.b == null) + s.c, "aTruec");
	}

	static int test_0_structure_to_ptr_struct_with_owner () {
		return CheckRoundTrip (new StructWithOwner { a = "a", b = new Owner { a = "b", c = "c" }, c = "d" }, s => s.a + s.b.a + (s.b.b == null) + s.b.c + s.c, "abTruecd");
	}

	static int test_0_structure_to_ptr_ring () {
		return CheckRoundTrip (new StructWithRing { a = "a", b = new Ring1 { a = "b", c = "c" }, c = "d" }, s => s.a + s.b.a + s.b.c + s.c, "abcd");
	}

	[StructLayout (LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	class ChainBase {
		[MarshalAs (UnmanagedType.LPWStr)] public string a;
		public ChainNode b;
	}

	[StructLayout (LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	class ChainNode {
		public ChainDerived b;
	}

	[StructLayout (LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	class ChainDerived : ChainBase {
		[MarshalAs (UnmanagedType.LPWStr)] public string c;
	}

	static int test_0_structure_to_ptr_chain () {
		if (Marshal.SizeOf (typeof (ChainBase)) != 2 * IntPtr.Size)
			return 1;
		if (Marshal.SizeOf (typeof (ChainDerived)) != 3 * IntPtr.Size)
			return 2;
		return CheckRoundTrip (new ChainDerived { a = "a", c = "c" }, s => s.a + (s.b == null) + s.c, "aTruec") * 10;
	}

	static int test_0_structure_to_ptr_owner_not_null () {
		IntPtr p = AllocZeroed (256);
		try {
			Marshal.StructureToPtr (new Owner { a = "a", b = new Owned (), c = "c" }, p, false);
			return Marshal.ReadIntPtr (p, Offset (typeof (Owner), "b")) != IntPtr.Zero ? 0 : 1;
		} catch (MarshalDirectiveException) {
			return 0;
		} finally {
			Marshal.DestroyStructure (p, typeof (Owner));
			Marshal.FreeHGlobal (p);
		}
	}

	static int test_0_ptr_to_structure_owner_not_null () {
		if (Type.GetType ("Mono.Runtime") == null)
			return 0;

		IntPtr p = AllocZeroed (256);
		try {
			Marshal.WriteIntPtr (p, Offset (typeof (Owner), "b"), p);
			Marshal.PtrToStructure (p, typeof (Owner));
			return 1;
		} catch (MarshalDirectiveException) {
			return 0;
		} finally {
			Marshal.FreeHGlobal (p);
		}
	}

	static int CheckNoNativeLayout (object o) {
		IntPtr p = AllocZeroed (256);
		try {
			Marshal.StructureToPtr (o, p, false);
			return 1;
		} catch (TypeLoadException) {
		} finally {
			Marshal.FreeHGlobal (p);
		}
		try {
			Marshal.SizeOf (o.GetType ());
			return 2;
		} catch (ArgumentException) {
		}
		try {
			Marshal.OffsetOf (o.GetType (), "a");
			return 3;
		} catch (ArgumentException) {
		}
		return 0;
	}

	static int test_0_no_native_layout_self_reference () {
		return CheckNoNativeLayout (new SelfReference ());
	}

	static int test_0_no_native_layout_recursive_base () {
		return CheckNoNativeLayout (new RecursiveBase ());
	}

	static int test_0_no_native_layout_recursive_derived () {
		return CheckNoNativeLayout (new RecursiveDerived ());
	}

	static int test_0_no_native_layout_recursive_struct () {
		return CheckNoNativeLayout (new InnerStruct ()) * 10 + CheckNoNativeLayout (new OuterClass ());
	}

	[DllImport ("libtest", EntryPoint="mono_test_cdecl_pointer", CallingConvention=CallingConvention.Cdecl)]
	static extern IntPtr pass_struct_with_recursive_base (ref StructWithRecursiveBase s);

	[DllImport ("libtest", EntryPoint="mono_test_cdecl_pointer", CallingConvention=CallingConvention.Cdecl)]
	static extern IntPtr pass_struct_with_owner (ref StructWithOwner s);

	[DllImport ("libtest", EntryPoint="mono_test_cdecl_pointer", CallingConvention=CallingConvention.Cdecl)]
	static extern IntPtr pass_owner ([In, Out] Owner o);

	static int test_0_pinvoke_recursive () {
		var s = new StructWithRecursiveBase { a = "a", c = "c" };
		pass_struct_with_recursive_base (ref s);
		if (s.a != "a" || s.b != null || s.c != "c")
			return 1;

		var t = new StructWithOwner { a = "a", b = new Owner { a = "b", c = "c" }, c = "d" };
		pass_struct_with_owner (ref t);
		if (t.a != "a" || t.b.a != "b" || t.b.b != null || t.b.c != "c" || t.c != "d")
			return 2;

		var o = new Owner { a = "a", c = "c" };
		pass_owner (o);
		if (o.a != "a" || o.b != null || o.c != "c")
			return 3;
		return 0;
	}

	delegate void RecursiveBaseDelegate (RecursiveBase a);
	delegate void OwnerDelegate (Owner a);

	static int test_0_recursive_delegate () {
		RecursiveBaseDelegate a = x => {};
		OwnerDelegate b = x => {};
		bool ok = Marshal.GetFunctionPointerForDelegate (a) != IntPtr.Zero && Marshal.GetFunctionPointerForDelegate (b) != IntPtr.Zero;
		GC.KeepAlive (a);
		GC.KeepAlive (b);
		return ok ? 0 : 1;
	}
}
