/*
 * A class can be used when a reference type of one of its fields or virtual methods can't be
 * loaded. Only the code which uses the field or the method fails. missing-field-type-lib.dll does not have the
 * types, missing-field-type-gone.dll does not exist when the test runs.
 * All the tests pass on .NET Framework 4.8.1.
 */
extern alias gone;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using System.Runtime.Serialization;
using System.Threading;

using GoneClass = gone::MissingClass;
using GoneLayout = gone::MissingLayout;
using GoneStruct = gone::MissingStruct;
using GoneNested1 = gone::MissingOuter1.Nested;
using GoneNested2 = gone::MissingOuter2.Nested;

[Serializable]
public class Instance {
	public int before = 1;
	public MissingClass missing;
	public object other;
	public int after = 2;

	public static int Static () { return 5; }
	public int Sum () { return before + after; }
	public string StoreNull () { missing = null; return "stored"; }
	public bool IsNull () { return missing == null; }
	[MethodImpl (MethodImplOptions.NoInlining)]
	public string NotRun (bool run) { if (run) missing = null; return "not run"; }
	public object Clone () { return MemberwiseClone (); }
}

public class Child : Instance {
	public int last = 3;
	public int SumAll () { return Sum () + last; }
}

public class Statics {
	public static MissingClass missing;
	[ThreadStatic] public static MissingClass missing_thread;
	public static int value = 6;

	public static int Value () { return value; }
	public static void StoreNull () { missing = null; }
}

public class Kinds {
	public MissingClass [] array;
	public MissingStruct [] struct_array;
	public MissingClass [,] array2;
	public IMissing iface;
	public MissingGeneric<int> generic;
	public List<MissingClass> list;
	public Dictionary<string, List<MissingStruct>> dictionary;
	public Action<MissingClass> action;
	public volatile MissingClass volatile_field;
	public const MissingEnum constant = MissingEnum.One;
	public unsafe MissingStruct* pointer;
	public int value = 8;

	public unsafe bool PointerIsNull () { return pointer == null; }
	public int Value () { return value; }
}

public class Derived : MissingBase {
}

public class HasDerived {
	public Derived derived;
	public int value = 9;
	public int Value () { return value; }
}

public class Generic<T> {
	public T first;
	public MissingClass missing;
	public int value = 10;

	public int Value () { return value; }
	public bool IsNull () { return missing == null; }
}

public class GenericDerived<T> {
	public Derived derived;
	public T value;
}

public struct Struct {
	public int a, b, c, d;
	public MissingClass missing;
}

public struct Pointer {
	public int a;
	public unsafe MissingStruct* missing;
	public int b, c, d, e;
}

public struct Marshaled {
	public int a;
	[MarshalAs (UnmanagedType.LPStruct)] public GoneLayout gone;
	public int b;
}

public struct Outer {
	public int a;
	public Marshaled m;
}

[StructLayout (LayoutKind.Sequential)]
public struct Nested {
	public int a;
	public Struct s;
}

public class StructField {
	public int value = 1;
	public MissingStruct missing;
}

public class StaticStructField {
	public int value = 1;
	public static MissingStruct missing;
}

public struct Broken {
	public MissingStruct missing;
}

public class BrokenField {
	public int value = 1;
	public Broken broken;
}

public class Late {
	public int before = 1;
	public GoneClass gone;
	public int after = 2;

	public string Store () { gone = new GoneClass (); return "stored " + gone.N; }
	public string Load () { return "loaded " + gone.N; }
}

public class LateGeneric<T> {
	public GoneClass gone;
	public T value;
}

public interface IMethods {
	MissingClass Return (string s);
	int Overload (int i);
	int Overload (MissingClass a);
	int Overload (MissingLayout a);
	int Behind (MissingStruct [] a, List<MissingEnum> b, ref MissingStruct c);
	T Generic<T> (T a, MissingClass b);
	MissingClass Property { get; set; }
	int Value ();
}

public class Methods : IMethods {
	public MissingClass Return (string s) { return null; }
	public int Overload (MissingLayout a) { return 1; }
	public int Overload (MissingClass a) { return 2; }
	public int Overload (int i) { return i; }
	public int Behind (MissingStruct [] a, List<MissingEnum> b, ref MissingStruct c) { return 3; }
	public T Generic<T> (T a, MissingClass b) { return a; }
	public MissingClass Property { get; set; }
	public int Value () { return 11; }
}

public class ExplicitMethods : Methods, IMethods {
	MissingClass IMethods.Return (string s) { return null; }
	int IMethods.Value () { return 12; }
}

public abstract class AbstractMethods<T> {
	public abstract MissingClass Return (T t);
	public virtual int Value (MissingClass a) { return 1; }
	public virtual int Value () { return 2; }
}

public class OverrideMethods : AbstractMethods<string> {
	public override MissingClass Return (string t) { return null; }
	public override int Value (MissingClass a) { return 3; }
	public override int Value () { return 13; }
}

public interface IGenericMethods<T> {
	MissingClass Return (T t, List<T> l);
	int Value ();
}

public class GenericMethods<T> : IGenericMethods<T> {
	public MissingClass Return (T t, List<T> l) { return null; }
	public int Value () { return 14; }
}

public interface IStructMethod {
	void Method (MissingStruct a);
	int Value ();
}

public class StructMethod : IStructMethod {
	public void Method (MissingStruct a) {}
	public int Value () { return 16; }
}

public interface ILateMethods {
	int Overload (GoneLayout a);
	int Overload (GoneClass a);
	GoneClass Return ();
	int Value ();
}

public class LateMethods : ILateMethods {
	public GoneClass Return () { return new GoneClass (); }
	public int Overload (GoneClass a) { return 1; }
	public int Overload (GoneLayout a) { return 2; }
	public int Value () { return 15; }
}

public interface IManyMethods {
	GoneClass A (GoneClass a);
	void B (GoneClass a);
	void C (GoneClass a);
	int Value ();
}

public class ManyMethods : IManyMethods {
	public GoneClass A (GoneClass a) { return a; }
	public void B (GoneClass a) {}
	public void C (GoneClass a) {}
	public int Value () { return 20; }
}

public class Remote : MarshalByRefObject {
	public virtual MissingClass Return () { return null; }
	public virtual int Value () { return 1; }
}

public class LateRemote : MarshalByRefObject {
	public virtual int Method (GoneClass a) { return 1; }
}

public class RemoteProxy : RealProxy {
	public RemoteProxy () : base (typeof (Remote)) {}
	public RemoteProxy (Type type) : base (type) {}
	public override IMessage Invoke (IMessage m) { return new ReturnMessage (17, null, 0, null, (IMethodCallMessage) m); }
}

public interface IGoneStructMethod {
	void Method (GoneStruct a);
	int Value ();
}

public class GoneStructMethod : IGoneStructMethod {
	public void Method (GoneStruct a) {}
	public int Value () { return 1; }
}

public interface INestedMethods {
	int Method (GoneNested1 a);
	int Method (GoneNested2 a);
	int Value ();
}

public class NestedMethods : INestedMethods {
	public virtual int Method (GoneNested1 a) { return 1; }
	public virtual int Method (GoneNested2 a) { return 2; }
	public virtual int Value () { return 3; }
}

public class NestedOverride : NestedMethods {
	public override int Method (GoneNested2 a) { return 4; }
	public override int Value () { return 5; }
}

public class StructMethodBase {
	public virtual int Method (GoneStruct a) { return 1; }
}

/* First used when the assembly can be found */
public class LateStructMethod : StructMethodBase {
	public override int Method (GoneStruct a) { return 2; }
}

public class MissingFieldTypeTests {
	const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
	static bool found;
	static int requests;

	static bool Throws<T> (Action a) where T : Exception
	{
		try {
			a ();
		} catch (T) {
			return true;
		} catch (Exception e) {
			Console.WriteLine ("expected " + typeof (T) + ", got " + e.GetType ());
			return false;
		}
		Console.WriteLine ("expected " + typeof (T));
		return false;
	}

	public static int test_3_new () { return new Instance ().Sum (); }
	public static int test_5_static_method () { return Instance.Static (); }
	public static int test_6_child () { return new Child ().SumAll (); }
	public static int test_3_clone () { return ((Instance) new Instance ().Clone ()).Sum (); }
	public static int test_6_statics () { return Statics.Value (); }
	public static int test_8_kinds () { return new Kinds ().Value (); }
	public static int test_9_base_class_missing () { return new HasDerived ().Value (); }
	public static int test_10_generic () { return new Generic<int> ().Value (); }
	public static int test_10_generic_shared () { return new Generic<string> ().Value (); }

	public static int test_0_store_null () { return Throws<TypeLoadException> (() => new Instance ().StoreNull ()) ? 0 : 1; }
	public static int test_0_load () { return Throws<TypeLoadException> (() => new Instance ().IsNull ()) ? 0 : 1; }
	public static int test_0_branch_not_run () { return Throws<TypeLoadException> (() => new Instance ().NotRun (false)) ? 0 : 1; }
	public static int test_0_static_store_null () { return Throws<TypeLoadException> (() => Statics.StoreNull ()) ? 0 : 1; }
	public static int test_0_thread_static_load () { return Throws<TypeLoadException> (() => (Statics.missing_thread == null).ToString ()) ? 0 : 1; }
	public static int test_0_pointer_load () { return Throws<TypeLoadException> (() => new Kinds ().PointerIsNull ()) ? 0 : 1; }
	public static int test_0_generic_load () { return Throws<TypeLoadException> (() => new Generic<int> ().IsNull ()) ? 0 : 1; }
	public static int test_0_generic_base_class_missing () { return Throws<TypeLoadException> (() => new GenericDerived<int> ().derived = null) ? 0 : 1; }

	public static int test_0_reflection ()
	{
		if (typeof (Instance).GetFields (All).Length != 4)
			return 1;
		foreach (var f in typeof (Kinds).GetFields (All)) {
			if (f.Name == "value")
				continue;
			if (!Throws<TypeLoadException> (() => f.FieldType.ToString ()))
				return 2;
		}
		var field = typeof (Instance).GetField ("missing");
		if (!field.IsPublic || field.IsStatic || field.DeclaringType != typeof (Instance))
			return 3;
		if (!Throws<TypeLoadException> (() => field.GetValue (new Instance ())))
			return 4;
		if (!Throws<TypeLoadException> (() => field.SetValue (new Instance (), null)))
			return 5;
		if (!Throws<TypeLoadException> (() => field.SetValue (new Instance (), "string")))
			return 6;
		if (!Throws<TypeLoadException> (() => typeof (Kinds).GetField ("constant").GetRawConstantValue ()))
			return 7;
		if (!Throws<InvalidOperationException> (() => field.GetRawConstantValue ()))
			return 8;
		if ((int) typeof (Instance).GetField ("after").GetValue (new Instance ()) != 2)
			return 9;
		return FormatterServices.GetSerializableMembers (typeof (Instance)).Length == 4 ? 0 : 10;
	}

	public static int test_0_gc ()
	{
		var list = new List<Instance> ();
		for (int i = 0; i < 20000; i++)
			list.Add (new Instance { before = i, other = new string ('a', 1 + i % 7) });
		GC.Collect ();
		GC.Collect ();
		for (int i = 0; i < list.Count; i++) {
			if (list [i].before != i || list [i].after != 2 || ((string) list [i].other).Length != 1 + i % 7)
				return 1;
		}
		return 0;
	}

	public static int test_7_struct ()
	{
		var array = new Struct [3];
		array [1].b = 3;
		array [2].d = 4;
		GC.Collect ();
		return array [1].b + array [2].d;
	}

	public static int test_0_marshal ()
	{
		if (!Throws<ArgumentException> (() => Marshal.SizeOf (typeof (Struct))))
			return 1;
		if (!Throws<ArgumentException> (() => Marshal.SizeOf (typeof (Nested))))
			return 2;
		IntPtr p = Marshal.AllocHGlobal (128);
		if (!Throws<TypeLoadException> (() => Marshal.StructureToPtr (new Struct (), p, false)))
			return 3;
		if (Marshal.SizeOf (typeof (Pointer)) != 2 * IntPtr.Size + 16 || (int) Marshal.OffsetOf (typeof (Pointer), "b") != 2 * IntPtr.Size)
			return 4;
		var pointer = new Pointer { a = 1, b = 2 };
		Marshal.StructureToPtr (pointer, p, false);
		if (Marshal.ReadInt32 (p) != 1 || Marshal.ReadInt32 (p, 2 * IntPtr.Size) != 2)
			return 5;
		var attributes = typeof (Marshaled).GetField ("gone").GetCustomAttributes (false);
		if (attributes.Length != 1 || ((MarshalAsAttribute) attributes [0]).Value != UnmanagedType.LPStruct)
			return 6;
		if (!Throws<ArgumentException> (() => Marshal.SizeOf (typeof (Marshaled))) || !Throws<ArgumentException> (() => Marshal.SizeOf (typeof (Outer))))
			return 7;
		Marshal.FreeHGlobal (p);
		return 0;
	}

	public static int test_11_interface_method () { return ((IMethods) new Methods ()).Value (); }
	public static int test_5_interface_overload () { return ((IMethods) new Methods ()).Overload (5); }
	public static int test_12_explicit_interface_method () { return ((IMethods) new ExplicitMethods ()).Value (); }
	public static int test_13_override () { return ((AbstractMethods<string>) new OverrideMethods ()).Value (); }
	public static int test_14_generic_interface_method () { return ((IGenericMethods<int>) new GenericMethods<int> ()).Value (); }
	public static int test_14_generic_interface_method_shared () { return ((IGenericMethods<string>) new GenericMethods<string> ()).Value (); }

	public static int test_16_struct_method () { return ((IStructMethod) new StructMethod ()).Value (); }

	public static int test_17_proxy () { return ((Remote) new RemoteProxy ().GetTransparentProxy ()).Value (); }

	public static int test_5_nested_overloads () { return ((INestedMethods) new NestedOverride ()).Value (); }

	public static int test_0_delegate ()
	{
		if (!Throws<TypeLoadException> (() => { Func<string, object> f = new Methods ().Return; }))
			return 1;
		if (!Throws<TypeLoadException> (() => { Func<string, object> f = ((IMethods) new Methods ()).Return; }))
			return 2;
		return typeof (Methods).GetMethod ("Return").IsGenericMethod ? 3 : 0;
	}

	public static int test_0_method_call ()
	{
		if (!Throws<TypeLoadException> (() => ((IMethods) new Methods ()).Return ("")))
			return 1;
		if (!Throws<TypeLoadException> (() => new Methods ().Return ("")))
			return 2;
		if (!Throws<TypeLoadException> (() => ((AbstractMethods<string>) new OverrideMethods ()).Return ("")))
			return 4;
		if (!Throws<TypeLoadException> (() => ((IGenericMethods<string>) new GenericMethods<string> ()).Return ("", null)))
			return 5;
		return typeof (Methods).GetMethods (All | BindingFlags.DeclaredOnly).Length == 9 ? 0 : 6;
	}

	/* The size of these fields is not known, the class can't be loaded. */
	public static int test_0_struct_field () { return Throws<TypeLoadException> (() => new StructField ().value++) ? 0 : 1; }
	public static int test_0_static_struct_field () { return Throws<TypeLoadException> (() => new StaticStructField ().value++) ? 0 : 1; }
	public static int test_0_broken_struct_field () { return Throws<TypeLoadException> (() => new BrokenField ().value++) ? 0 : 1; }

	static Assembly Resolve (object sender, ResolveEventArgs args)
	{
		if (!args.Name.StartsWith ("missing-field-type-gone,"))
			return null;
		requests++;
		return found ? Assembly.LoadFile (Path.Combine (AppDomain.CurrentDomain.BaseDirectory, "missing-field-type-late.dll")) : null;
	}

	static object NewLate () { return new Late (); }
	static object NewManyMethods () { return new ManyMethods (); }
	static int CallRemote (LateRemote r) { return r.Method (null); }
	static int CallRemoteAgain (LateRemote r) { return r.Method (null); }

	/* The assembly is found after the class was loaded and used. */
	public static int test_0_late ()
	{
		if (!Throws<ArgumentException> (() => Marshal.SizeOf (typeof (Marshaled))) || !Throws<ArgumentException> (() => Marshal.SizeOf (typeof (Outer))))
			return 19;
		var old = (Late) NewLate ();
		if (((ILateMethods) new LateMethods ()).Value () != 15)
			return 15;
		if (!Throws<FileNotFoundException> (() => ((ILateMethods) new LateMethods ()).Return ()))
			return 16;
		if (typeof (LateGeneric<int>).GetFields ().Length != 2)
			return 10;
		if (!Throws<FileNotFoundException> (() => new Late ().Store ()))
			return 1;
		if (!Throws<FileNotFoundException> (() => typeof (Late).GetField ("gone").FieldType.ToString ()))
			return 2;
		if (!GoneStructFails (() => ((IGoneStructMethod) new GoneStructMethod ()).Value ()))
			return 18;
		AppDomain.CurrentDomain.AssemblyResolve += Resolve;
		if (!Throws<FileNotFoundException> (() => new Late ().Store ()))
			return 3;
		if (requests == 0)
			return 4;
		int before = requests;
		if (((IManyMethods) NewManyMethods ()).Value () != 20 || requests != before)
			return 20;
		var remote = (LateRemote) new RemoteProxy (typeof (LateRemote)).GetTransparentProxy ();
		if (!Throws<FileNotFoundException> (() => CallRemote (remote)))
			return 21;
		found = true;
		if (CallLateStruct () != 2)
			return 23;
		if (CallRemote (remote) != 17 || CallRemoteAgain (remote) != 17)
			return 22;

		int errors = 0;
		var threads = new Thread [8];
		for (int i = 0; i < threads.Length; i++) {
			threads [i] = new Thread (() => {
				try {
					if (new Late ().Store () != "stored 7" || typeof (Late).GetField ("gone").FieldType.Name != "MissingClass")
						Interlocked.Increment (ref errors);
				} catch (Exception e) {
					Console.WriteLine (e);
					Interlocked.Increment (ref errors);
				}
			});
			threads [i].Start ();
		}
		foreach (var t in threads)
			t.Join ();
		if (errors != 0)
			return 5;

		if (old.Store () != "stored 7")
			return 6;
		if (!LateMethodCalls (new LateMethods ()))
			return 17;
		GC.Collect ();
		if (old.Load () != "loaded 7" || old.before + old.after != 3)
			return 7;
		if (!Throws<ArgumentException> (() => typeof (Late).GetField ("gone").SetValue (old, "string")))
			return 8;
		if (!LateGenericStore ())
			return 9;

		/* The native layout is still unknown */
		IntPtr p = Marshal.AllocHGlobal (128);
		if (!Throws<ArgumentException> (() => Marshal.SizeOf (typeof (Marshaled))))
			return 11;
		if (!Throws<TypeLoadException> (() => Marshal.StructureToPtr (new Marshaled (), p, false)))
			return 12;
		if (!Throws<TypeLoadException> (() => Marshal.PtrToStructure (p, typeof (Outer))))
			return 13;
		Marshal.FreeHGlobal (p);
		return LateGC () ? 0 : 14;
	}

	static int CallLateStruct () { return ((StructMethodBase) new LateStructMethod ()).Method (new GoneStruct ()); }

	static bool LateMethodCalls (ILateMethods m)
	{
		return m.Overload ((GoneClass) null) == 1 && m.Overload ((GoneLayout) null) == 2 && m.Return ().N == 7 && typeof (LateMethods).GetMethod ("Return").ReturnType.Name == "MissingClass";
	}

	/* The type of the exception is not the same on .NET Framework */
	static bool GoneStructFails (Func<int> f)
	{
		try {
			return f () == 0;
		} catch (Exception e) {
			return e is FileNotFoundException || e is TypeLoadException;
		}
	}

	static bool LateGC ()
	{
		var list = new List<Late> ();
		for (int i = 0; i < 2000; i++)
			list.Add (new Late { gone = new GoneClass { N = i } });
		for (int i = 0; i < 5; i++) {
			GC.Collect ();
			for (int j = 0; j < 20000; j++)
				new GoneClass { N = -1 }.ToString ();
		}
		for (int i = 0; i < list.Count; i++) {
			if (list [i].gone.N != i)
				return false;
		}
		return true;
	}

	static bool LateGenericStore ()
	{
		var g = new LateGeneric<int> ();
		g.gone = new GoneClass ();
		return g.gone.N == 7;
	}

	public static int Main (string [] args)
	{
		return TestDriver.RunTests (typeof (MissingFieldTypeTests), args);
	}
}
