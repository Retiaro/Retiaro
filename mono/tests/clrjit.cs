//
// Replace compileMethod () in the object that getJit () of clrjit.dll gives, as some
// protected applications do to give the IL of their methods when they are compiled.
//

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

[assembly: System.Diagnostics.Debuggable (System.Diagnostics.DebuggableAttribute.DebuggingModes.IgnoreSymbolStoreSequencePoints)]

struct Triple { public int A, B, C; }

class Box<T> {
	[MethodImpl (MethodImplOptions.NoInlining)]
	public static string Name (T value) { return typeof (T).Name + value; }
}

public static class ModuleInitializer {
	public static Action Run;
	public static void Call () { Run (); }
}

unsafe class Tests {
	[DllImport ("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryW (string name);
	[DllImport ("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW (string name);
	[DllImport ("kernel32", CharSet = CharSet.Unicode)] static extern int GetModuleFileNameW (IntPtr module, StringBuilder name, int size);
	[DllImport ("kernel32")] static extern bool VirtualProtect (IntPtr address, IntPtr size, int protect, out int old);
	[DllImport ("clrjit.dll")] static extern IntPtr getJit ();

	[UnmanagedFunctionPointer (CallingConvention.StdCall)]
	delegate int CompileMethod (IntPtr self, IntPtr comp, byte *info, uint flags, IntPtr *entry, int *size);
	[UnmanagedFunctionPointer (CallingConvention.StdCall)]
	delegate void GetVersionIdentifier (IntPtr self, out Guid id);
	[UnmanagedFunctionPointer (CallingConvention.ThisCall)]
	delegate void GetEHInfo (IntPtr comp, IntPtr method, int index, int *clause);
	[UnmanagedFunctionPointer (CallingConvention.StdCall)]
	delegate int GetMethodDefFromMethod (IntPtr comp, IntPtr method);
	[UnmanagedFunctionPointer (CallingConvention.StdCall)]
	delegate IntPtr GetMethodName (IntPtr comp, IntPtr method, IntPtr *class_name);
	[UnmanagedFunctionPointer (CallingConvention.StdCall)]
	delegate int GetJitFlags (IntPtr comp, ulong *flags, int size);
	[UnmanagedFunctionPointer (CallingConvention.StdCall)]
	delegate int GetArchitecture (IntPtr comp);

	/* CORINFO_METHOD_INFO */
	static readonly int CODE = 2 * IntPtr.Size, CODE_SIZE = 3 * IntPtr.Size, MAX_STACK = CODE_SIZE + 4, EH_COUNT = CODE_SIZE + 8, OPTIONS = CODE_SIZE + 12;
	static readonly int LOCALS = IntPtr.Size == 8 ? 152 : 84, INFO_SIZE = IntPtr.Size == 8 ? 256 : 136, SIG_SIZE = IntPtr.Size == 8 ? 104 : 52;
	const int SLOT_GET_EH_INFO = 8, SLOT_GET_METHOD_DEF = 116, SLOT_GET_METHOD_NAME = 117, SLOT_ARCHITECTURE = 177, SLOT_JIT_FLAGS = 178, SLOT_COUNT = 179;

	static IntPtr jit, original;
	static CompileMethod call_original, hook;
	static GetEHInfo get_eh;
	static byte *seen_info;
	static IntPtr target, donor_info, new_code, new_table, native_code;
	static int new_code_size, calls, result, method_def, architecture, flags_size;
	static ulong jit_flags;
	static string method_name, class_name;
	static bool take_locals, replace_eh, ask, throw_exception, read_null;
	static string null_string;
	static bool busy;

	static int Hook (IntPtr self, IntPtr comp, byte *info, uint flags, IntPtr *entry, int *size)
	{
		if (*(IntPtr *)info != target || busy)
			return call_original (self, comp, info, flags, entry, size);

		busy = true;
		calls++;
		if (throw_exception) {
			busy = false;
			throw new ApplicationException ("hook");
		}
		if (read_null) {
			busy = false;
			return null_string.Length;
		}
		for (int i = 0; i < INFO_SIZE; ++i)
			seen_info [i] = info [i];

		if (ask) {
			IntPtr name;
			method_def = Slot<GetMethodDefFromMethod> (comp, SLOT_GET_METHOD_DEF) (comp, target);
			method_name = Marshal.PtrToStringAnsi (Slot<GetMethodName> (comp, SLOT_GET_METHOD_NAME) (comp, target, &name));
			class_name = Marshal.PtrToStringAnsi (name);
			architecture = Slot<GetArchitecture> (comp, SLOT_ARCHITECTURE) (comp);
			ulong value;
			flags_size = Slot<GetJitFlags> (comp, SLOT_JIT_FLAGS) (comp, &value, 8);
			jit_flags = value;
		}

		int res = result;
		if (res == 0) {
			if (new_code != IntPtr.Zero) {
				*(IntPtr *)(info + CODE) = new_code;
				*(int *)(info + CODE_SIZE) = new_code_size;
			}
			if (take_locals) {
				*(int *)(info + MAX_STACK) = *(int *)((byte *)donor_info + MAX_STACK);
				*(int *)(info + OPTIONS) = *(int *)((byte *)donor_info + OPTIONS);
				for (int i = 0; i < SIG_SIZE; ++i)
					info [LOCALS + i] = ((byte *)donor_info) [LOCALS + i];
			}
			IntPtr table = *(IntPtr *)comp;
			if (replace_eh) {
				*(int *)(info + EH_COUNT) = 1;
				for (int i = 0; i < SLOT_COUNT; ++i)
					((IntPtr *)new_table) [i] = ((IntPtr *)table) [i];
				((IntPtr *)new_table) [SLOT_GET_EH_INFO] = Marshal.GetFunctionPointerForDelegate (get_eh);
				*(IntPtr *)comp = new_table;
			}
			busy = false;
			res = call_original (self, comp, info, flags, entry, size);
			*(IntPtr *)comp = table;
			if (native_code != IntPtr.Zero)
				*entry = native_code;
		}
		busy = false;
		return res;
	}

	/* On x86, the methods of the interfaces get their object in ecx */
	static T Slot<T> (IntPtr self, int slot) where T : class
	{
		IntPtr function = (*(IntPtr **)self) [slot];
		if (IntPtr.Size == 4) {
			/* pop eax; pop ecx; push eax; mov edx, function; jmp edx */
			byte [] code = { 0x58, 0x59, 0x50, 0xba, 0, 0, 0, 0, 0xff, 0xe2 };
			int old;
			BitConverter.GetBytes ((int)function).CopyTo (code, 4);
			function = Marshal.AllocHGlobal (code.Length);
			Marshal.Copy (code, 0, function, code.Length);
			VirtualProtect (function, (IntPtr)code.Length, 0x40, out old);
		}
		return (T)(object)Marshal.GetDelegateForFunctionPointer (function, typeof (T));
	}

	static int eh_calls;
	static int [] eh_clause;

	static void ReplacedEHInfo (IntPtr comp, IntPtr method, int index, int *clause)
	{
		eh_calls++;
		for (int i = 0; i < 6; ++i)
			clause [i] = eh_clause [i];
	}

	static void Protect (IntPtr address, int size, Action write)
	{
		int old;
		VirtualProtect (address, (IntPtr)size, 0x40, out old);
		write ();
		VirtualProtect (address, (IntPtr)size, old, out old);
	}

	static void Install (bool on)
	{
		IntPtr table = *(IntPtr *)jit;
		IntPtr value = on ? Marshal.GetFunctionPointerForDelegate (hook) : original;
		Protect (table, IntPtr.Size, () => *(IntPtr *)table = value);
	}

	static MethodInfo Method (string name)
	{
		return typeof (Tests).GetMethod (name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
	}

	static void Watch (MethodBase method)
	{
		target = method.MethodHandle.Value;
		new_code = native_code = IntPtr.Zero;
		calls = result = eh_calls = 0;
		take_locals = replace_eh = ask = throw_exception = read_null = false;
	}

	static void GiveCode (byte [] code)
	{
		new_code = Marshal.AllocHGlobal (code.Length);
		new_code_size = code.Length;
		Marshal.Copy (code, 0, new_code, code.Length);
	}

	static void GiveNativeCode (byte [] code)
	{
		IntPtr address = Marshal.AllocHGlobal (code.Length);
		int old;
		Marshal.Copy (code, 0, address, code.Length);
		VirtualProtect (address, (IntPtr)code.Length, 0x40, out old);
		native_code = address;
	}

	/* The methods to compile */

	[MethodImpl (MethodImplOptions.NoInlining)] static int Plain (int x) { long a = x; string s = "a" + x; return (int)a * 3 + s.Length; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int ReplacedCode (int x) { return x - 1; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int Donor (int x) { long a = x; string s = "q" + x; double d = x * 2.5; int [] v = { x, 1, 3 }; foreach (int i in v) a += i; return (int)(a + s.Length + d); }
	[MethodImpl (MethodImplOptions.NoInlining)] static int ReplacedLocals (int x) { return x - 1; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int Damaged (int x) { return x * 0x12345677 + 0x7654321; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int ReplacedHandlers (int x) { return x - 1; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int ChangedHandler (int x) { try { if (x > 0) throw new ArgumentException ("abc"); return 1; } catch (InvalidOperationException e) { return e.Message.Length; } }
	[MethodImpl (MethodImplOptions.NoInlining)] static int Handlers (int x) { int r = 0; try { try { if (x > 0) throw new ArgumentException ("abc"); } catch (ArgumentException e) when (e.Message.Length == x) { r = 10; } } finally { r += 5; } return r; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int BadCode (int x) { return x - 1; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int OutOfMemory (int x) { return x - 1; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int InternalError (int x) { return x - 1; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int GarbageCode (int x) { return x - 1; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int NativeCode (int x) { return x - 1; }
	[MethodImpl (MethodImplOptions.NoInlining)] static T Generic<T> (T x) { return x; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int Prepared (int x) { return x - 1; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int Removed (int x) { return x - 1; }
	[MethodImpl (MethodImplOptions.NoInlining | MethodImplOptions.Synchronized)] static int Synchronized (int x) { return x - 1; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int Nested () { return calls + 1; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int Thrown (int x) { return x - 1; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int AfterThrown (int x) { return x - 1; }
	static int Small (int x) { return x - 1; }
	[MethodImpl (MethodImplOptions.NoInlining)] static int CallsSmall (int x) { return Small (x) * 2; }

	static int failures, checks;

	static void Check (string what, object expected, Func<object> run)
	{
		object value;

		try {
			value = run ();
		} catch (Exception e) {
			value = e.GetType ().Name + ": " + e.Message;
		}
		checks++;
		if (!Equals (expected, value)) {
			failures++;
			Console.WriteLine ("FAILED {0}: got {1} instead of {2}", what, value, expected);
		}
	}

	static int GetField (int offset) { return *(int *)(seen_info + offset); }

	static void test_info ()
	{
		var method = Method ("Plain");
		var body = method.GetMethodBody ();
		byte [] il = body.GetILAsByteArray ();

		Watch (method);
		ask = true;
		Check ("plain", 17, () => Plain (5));
		Check ("plain calls", 1, () => calls);
		Check ("il size", il.Length, () => GetField (CODE_SIZE));
		Check ("il", BitConverter.ToString (il), () => {
			byte [] seen = new byte [il.Length];
			Marshal.Copy (*(IntPtr *)(seen_info + CODE), seen, 0, seen.Length);
			return BitConverter.ToString (seen);
		});
		Check ("il in the module", true, () => {
			long offset = (*(IntPtr *)(seen_info + CODE)).ToInt64 () - Marshal.GetHINSTANCE (typeof (Tests).Module).ToInt64 ();
			return offset > 0 && offset < 0x100000;
		});
		Check ("stack", body.MaxStackSize, () => GetField (MAX_STACK));
		Check ("clauses", 0, () => GetField (EH_COUNT));
		Check ("options", 0x10, () => GetField (OPTIONS));
		Check ("region", 3, () => GetField (OPTIONS + 4));
		Check ("locals", body.LocalVariables.Count << 16 | 0x101, () => GetField (LOCALS + 3 * IntPtr.Size));
		Check ("arguments", 1 << 16 | 8, () => GetField (LOCALS - SIG_SIZE + 3 * IntPtr.Size));
		Check ("token", method.MetadataToken, () => method_def);
		Check ("name", "Plain", () => method_name);
		Check ("class name", "Tests", () => class_name);
		Check ("architecture", IntPtr.Size == 8 ? 0x8664 : 0x14c, () => architecture);
		Check ("flags size", 8, () => flags_size);
		Check ("module handle", *(IntPtr *)(seen_info + IntPtr.Size), () => {
			var flags = BindingFlags.Instance | BindingFlags.NonPublic;
			object module = typeof (ModuleHandle).GetField ("m_ptr", flags).GetValue (typeof (Tests).Module.ModuleHandle);
			return module.GetType ().GetField ("m_pData", flags).GetValue (module);
		});
		Check ("second call", 17, () => Plain (5));
		Check ("compiled once", 1, () => calls);
	}

	static void test_code ()
	{
		Watch (Method ("ReplacedCode"));
		GiveCode (new byte [] { 0x02, 0x1f, 100, 0x58, 0x2a }); /* return x + 100 */
		Check ("replaced code", 105, () => ReplacedCode (5));
		for (int i = 0; i < new_code_size; ++i)
			((byte *)new_code) [i] = 0xff;
		Check ("replaced code, after a change of the buffer", 106, () => ReplacedCode (6));

		Watch (Method ("Donor"));
		Check ("donor", 28, () => Donor (5));
		byte *copy = (byte *)Marshal.AllocHGlobal (INFO_SIZE);
		for (int i = 0; i < INFO_SIZE; ++i)
			copy [i] = seen_info [i];
		Watch (Method ("ReplacedLocals"));
		donor_info = (IntPtr)copy;
		new_code = *(IntPtr *)(copy + CODE);
		new_code_size = *(int *)(copy + CODE_SIZE);
		take_locals = true;
		Check ("replaced locals", 28, () => ReplacedLocals (5));

		var damaged = Method ("Damaged");
		byte [] il = damaged.GetMethodBody ().GetILAsByteArray ();
		byte *module = (byte *)Marshal.GetHINSTANCE (typeof (Tests).Module);
		byte *found = null;
		for (int i = 0x2000; i < 0x4000 && found == null; ++i) {
			int j = 0;
			while (j < il.Length && module [i + j] == il [j])
				j++;
			if (j == il.Length)
				found = module + i;
		}
		Check ("body found", true, () => found != null);
		Protect ((IntPtr)found, il.Length, () => {
			for (int i = 0; i < il.Length; ++i)
				found [i] = 0xff;
		});
		Watch (damaged);
		GiveCode (il);
		Check ("damaged il", 5 * 0x12345677 + 0x7654321, () => Damaged (5));
		Check ("damaged il calls", 1, () => calls);
	}

	static void test_handlers ()
	{
		Watch (Method ("Handlers"));
		Check ("handlers", 15, () => Handlers (3));
		Check ("handlers count", 2, () => GetField (EH_COUNT));

		int token = 0;
		foreach (var clause in Method ("Handlers").GetMethodBody ().ExceptionHandlingClauses)
			token |= (int)clause.Flags;
		Check ("handlers kinds", 3, () => token);

		/* try { throw null; } catch { return 7; } */
		Watch (Method ("ReplacedHandlers"));
		GiveCode (new byte [] { 0x14, 0x7a, 0x26, 0xde, 0x00, 0x1d, 0x2a });
		replace_eh = true;
		eh_clause = new int [] { 0, 0, 2, 2, 3, typeof (Tests).Module.GetType ("Failure").MetadataToken };
		Check ("handler of another type", "NullReferenceException", () => {
			try { return ReplacedHandlers (5); } catch (Exception e) { return e.GetType ().Name; }
		});
		Check ("getEHinfo calls", true, () => eh_calls > 0);

		Watch (Method ("ChangedHandler"));
		eh_clause = null;
		foreach (var clause in Method ("ChangedHandler").GetMethodBody ().ExceptionHandlingClauses)
			eh_clause = new int [] { 2, clause.TryOffset, clause.TryLength, clause.HandlerOffset, clause.HandlerLength, 0 };
		Check ("handler", "ArgumentException", () => {
			try { return ChangedHandler (5); } catch (Exception e) { return e.GetType ().Name; }
		});
		Check ("handler calls", 1, () => calls);
	}

	static void test_errors ()
	{
		Watch (Method ("BadCode"));
		result = unchecked ((int)0x80000001);
		Check ("CORJIT_BADCODE", "InvalidProgramException: Common Language Runtime detected an invalid program.", () => BadCode (5));
		Watch (Method ("OutOfMemory"));
		result = unchecked ((int)0x80000002);
		Check ("CORJIT_OUTOFMEM", "OutOfMemoryException", () => {
			try { return OutOfMemory (5); } catch (Exception e) { return e.GetType ().Name; }
		});
		Watch (Method ("InternalError"));
		result = unchecked ((int)0x80000003);
		Check ("CORJIT_INTERNALERROR", "InvalidProgramException: " + (IntPtr.Size == 8 ? "Common Language Runtime detected an invalid program." : "JIT Compiler encountered an internal limitation."), () => InternalError (5));
		Watch (Method ("GarbageCode"));
		GiveCode (new byte [] { 0xff, 0xff, 0xff, 0xff });
		Check ("garbage", "InvalidProgramException", () => {
			try { return GarbageCode (5); } catch (Exception e) { return e.GetType ().Name; }
		});
		Watch (Method ("NativeCode"));
		GiveNativeCode (new byte [] { 0xb8, 77, 0, 0, 0, 0xc3 });
		/* Not supported by Mono */
		Check ("native code", typeof (object).Assembly.GetType ("Mono.RuntimeClassHandle") != null ? (object)"NotSupportedException" : 77, () => {
			try { return NativeCode (5); } catch (Exception e) { return e.GetType ().Name; }
		});
	}

	static void test_kinds ()
	{
		Watch (Method ("Generic").MakeGenericMethod (typeof (int)));
		Check ("generic method", 5, () => Generic (5));
		Check ("generic method calls", 1, () => calls);
		Watch (typeof (Box<Triple>).GetMethod ("Name"));
		Check ("generic class", "TripleTriple", () => Box<Triple>.Name (new Triple ()));
		Check ("generic class calls", 1, () => calls);
		Check ("shared generic class", "Strings", () => Box<string>.Name ("s"));
		Check ("list of a struct", 1, () => { var list = new List<Triple> (); list.Add (new Triple ()); return list.Count; });

		Watch (Method ("Synchronized"));
		Check ("synchronized", 4, () => Synchronized (5));
		Check ("synchronized calls", 1, () => calls);

		Watch (Method ("CallsSmall"));
		GiveCode (new byte [] { 0x02, 0x1f, 100, 0x58, 0x2a });
		Check ("caller of a small method", 105, () => CallsSmall (5));

		target = IntPtr.Zero;
		Check ("dynamic method", 12, () => {
			var method = new DynamicMethod ("dynamic", typeof (int), new Type [] { typeof (int) }, typeof (Tests));
			var gen = method.GetILGenerator ();
			gen.DeclareLocal (typeof (int));
			gen.DeclareLocal (typeof (List<string>));
			gen.BeginExceptionBlock ();
			gen.Emit (OpCodes.Ldnull);
			gen.Emit (OpCodes.Throw);
			gen.BeginCatchBlock (typeof (NullReferenceException));
			gen.Emit (OpCodes.Pop);
			gen.Emit (OpCodes.Ldc_I4_7);
			gen.Emit (OpCodes.Stloc_0);
			gen.EndExceptionBlock ();
			gen.Emit (OpCodes.Ldloc_0);
			gen.Emit (OpCodes.Ldarg_0);
			gen.Emit (OpCodes.Add);
			gen.Emit (OpCodes.Ret);
			return ((Func<int, int>)method.CreateDelegate (typeof (Func<int, int>))) (5);
		});
	}

	static void test_prepare ()
	{
		Watch (Method ("Prepared"));
		Check ("prepared", 1, () => { RuntimeHelpers.PrepareMethod (Method ("Prepared").MethodHandle); return calls; });
		Check ("after prepared", 4, () => Prepared (5));
		Check ("prepared calls", 1, () => calls);
	}

	/* Classes whose initializer replaces compileMethod () */
	class ExplicitClass { static ExplicitClass () { Install (true); } [MethodImpl (MethodImplOptions.NoInlining)] public static int Method () { return 7; } }
	class ExplicitGeneric<T> { static ExplicitGeneric () { Install (true); } [MethodImpl (MethodImplOptions.NoInlining)] public static int Method () { return 7; } }
	struct ExplicitStruct { static ExplicitStruct () { Install (true); } [MethodImpl (MethodImplOptions.NoInlining)] public int Method () { return 7; } }
	class ImplicitClass { static int value = Init (); static int Init () { Install (true); return 7; } [MethodImpl (MethodImplOptions.NoInlining)] public static int Method () { return value; } }
	class RecursiveClass { static int value; static RecursiveClass () { Install (true); value = Method () + 6; } [MethodImpl (MethodImplOptions.NoInlining)] public static int Method () { return value + 1; } }

	class NestedClass { public static int value = Nested (); }

	static void test_nested ()
	{
		/* return NestedClass.value + 100 */
		Watch (Method ("Nested"));
		int token = typeof (NestedClass).GetField ("value").MetadataToken;
		GiveCode (new byte [] { 0x7e, (byte)token, (byte)(token >> 8), (byte)(token >> 16), (byte)(token >> 24), 0x1f, 100, 0x58, 0x2a });
		Check ("method that its own compilation calls", 200, () => Nested ());
	}

	static void CheckInitializer (string name, Type type, int expected_calls, int expected, Func<object> run)
	{
		Install (false);
		Watch (type.GetMethod ("Method"));
		Check (name + " initializer", expected, run);
		Check (name + " initializer calls", expected_calls, () => calls);
	}

	static void test_class_initializer ()
	{
		CheckInitializer ("explicit class", typeof (ExplicitClass), 1, 7, () => ExplicitClass.Method ());
		CheckInitializer ("explicit generic", typeof (ExplicitGeneric<int>), 1, 7, () => ExplicitGeneric<int>.Method ());
		CheckInitializer ("explicit struct", typeof (ExplicitStruct), 1, 7, () => new ExplicitStruct ().Method ());
		CheckInitializer ("implicit class", typeof (ImplicitClass), 0, 7, () => ImplicitClass.Method ());
		CheckInitializer ("recursive class", typeof (RecursiveClass), 1, 8, () => RecursiveClass.Method ());
	}

	static readonly string directory = System.IO.Path.GetTempPath ();

	/* A module with an initializer, which calls ModuleInitializer.Call () */
	static string CreateModule (string name)
	{
		string file = name + "-" + IntPtr.Size + ".dll";
		var assembly = AppDomain.CurrentDomain.DefineDynamicAssembly (new AssemblyName (name), AssemblyBuilderAccess.Save, directory);
		var module = assembly.DefineDynamicModule (name, file);
		var il = module.DefineGlobalMethod (".cctor", MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName, typeof (void), Type.EmptyTypes).GetILGenerator ();
		il.Emit (OpCodes.Call, typeof (ModuleInitializer).GetMethod ("Call"));
		il.Emit (OpCodes.Ret);
		module.CreateGlobalFunctions ();
		var type = module.DefineType ("Class", TypeAttributes.Public);
		il = type.DefineMethod ("Method", MethodAttributes.Public | MethodAttributes.Static, typeof (int), Type.EmptyTypes).GetILGenerator ();
		il.Emit (OpCodes.Ldc_I4_7);
		il.Emit (OpCodes.Ret);
		type.CreateType ();
		assembly.Save (file);
		return System.IO.Path.Combine (directory, file);
	}

	static Func<int> GetFunction (Assembly assembly, string type, string method)
	{
		return (Func<int>)Delegate.CreateDelegate (typeof (Func<int>), assembly.GetType (type).GetMethod (method));
	}

	static Assembly LoadAndDelete (string file)
	{
		var assembly = Assembly.Load (System.IO.File.ReadAllBytes (file));
		System.IO.File.Delete (file);
		return assembly;
	}

	static int runs;

	static void CallInDomain ()
	{
		runs = 0;
		ModuleInitializer.Run = () => runs++;
		var function = GetFunction (Assembly.LoadFrom ((string)AppDomain.CurrentDomain.GetData ("file")), "Class", "Method");
		AppDomain.CurrentDomain.SetData ("result", function () * 10 + runs);
	}

	/* The initializer of a module must run before its first method is compiled */
	static void test_module_initializer ()
	{
		var assembly = LoadAndDelete (CreateModule ("clrjit-module"));
		ModuleInitializer.Run = () => { runs++; Install (true); };
		Install (false);
		Watch (assembly.GetType ("Class").GetMethod ("Method"));
		var function = GetFunction (assembly, "Class", "Method");
		Check ("module initializer method", 7, () => function ());
		Check ("module initializer runs", 1, () => runs);
		Check ("module initializer calls", 1, () => calls);

		Install (false);
		assembly = LoadAndDelete (CreateModule ("clrjit-failed"));
		ModuleInitializer.Run = () => { runs++; throw new ApplicationException ("module"); };
		runs = 0;
		for (int i = 0; i < 2; ++i) {
			Check ("failed module initializer " + i, "TypeInitializationException ApplicationException", () => {
				try { return GetFunction (assembly, "Class", "Method") (); } catch (Exception e) { return e.GetType ().Name + " " + (e.InnerException != null ? e.InnerException.GetType ().Name : ""); }
			});
		}
		Check ("failed module initializer runs", 1, () => runs);

		assembly = LoadAndDelete (CreateModule ("clrjit-threads"));
		var started = new ManualResetEvent (false);
		var calling = new ManualResetEvent (false);
		bool finished = false, seen = false;
		ModuleInitializer.Run = () => { started.Set (); calling.WaitOne (); Thread.Sleep (300); finished = true; };
		var first = new Thread (() => GetFunction (assembly, "Class", "Method") ());
		first.Start ();
		started.WaitOne ();
		var second = new Thread (() => { calling.Set (); GetFunction (assembly, "Class", "Method") (); seen = finished; });
		second.Start ();
		first.Join ();
		second.Join ();
		Check ("module initializer of another thread", true, () => seen);

		string file = CreateModule ("clrjit-domains");
		var domains = new AppDomain [2];
		for (int i = 0; i < 2; ++i) {
			domains [i] = AppDomain.CreateDomain ("domain" + i, null, AppDomain.CurrentDomain.SetupInformation);
			domains [i].SetData ("file", file);
			domains [i].DoCallBack (CallInDomain);
			Check ("module initializer of domain " + i, 71, () => domains [i].GetData ("result"));
		}
		foreach (var domain in domains)
			AppDomain.Unload (domain);
		System.IO.File.Delete (file);
	}

	/* Methods which use types of an assembly that does not exist */
	static void test_missing_types ()
	{
		string name = "clrjit-user", file = name + IntPtr.Size + ".dll";
		var missing = AppDomain.CurrentDomain.DefineDynamicAssembly (new AssemblyName ("clrjit-missing"), AssemblyBuilderAccess.Save, directory).DefineDynamicModule ("clrjit-missing", "clrjit-missing.dll");
		var missing_struct = missing.DefineType ("MissingStruct", TypeAttributes.Public, typeof (ValueType)).CreateType ();
		var missing_exception = missing.DefineType ("MissingException", TypeAttributes.Public, typeof (Exception)).CreateType ();
		var user = AppDomain.CurrentDomain.DefineDynamicAssembly (new AssemblyName (name), AssemblyBuilderAccess.Save, directory);
		var type = user.DefineDynamicModule (name, file).DefineType ("Class", TypeAttributes.Public);
		foreach (string kind in new string [] { "Local", "Catch" }) {
			for (int i = 0; i < 2; ++i) {
				var il = type.DefineMethod (kind + i, MethodAttributes.Public | MethodAttributes.Static, typeof (int), Type.EmptyTypes).GetILGenerator ();
				if (kind == "Local") {
					il.DeclareLocal (typeof (int));
					var local = il.DeclareLocal (missing_struct);
					il.DeclareLocal (typeof (int));
					il.Emit (OpCodes.Ldloca, local);
					il.Emit (OpCodes.Initobj, missing_struct);
				} else {
					il.BeginExceptionBlock ();
					il.Emit (OpCodes.Ldnull);
					il.Emit (OpCodes.Throw);
					il.BeginCatchBlock (missing_exception);
					il.Emit (OpCodes.Pop);
					il.EndExceptionBlock ();
				}
				il.Emit (OpCodes.Ldc_I4_7);
				il.Emit (OpCodes.Ret);
			}
		}
		type.CreateType ();
		user.Save (file);
		var assembly = LoadAndDelete (System.IO.Path.Combine (directory, file));

		foreach (string kind in new string [] { "Local", "Catch" }) {
			for (int i = 0; i < 2; ++i) {
				Install (i == 1);
				Watch (assembly.GetType ("Class").GetMethod (kind + i));
				var function = GetFunction (assembly, "Class", kind + i);
				Check ("missing type " + kind + i, "FileNotFoundException True", () => {
					try { return function (); } catch (Exception e) { return e.GetType ().Name + " " + e.Message.Contains ("clrjit-missing"); }
				});
				Check ("missing type calls " + kind + i, i, () => calls);
			}
		}
	}

	[MethodImpl (MethodImplOptions.NoInlining)]
	static string CatchThrown ()
	{
		try { return "" + Thrown (5); } catch (Exception e) { return e.GetType ().Name; }
	}

	static void test_abort ()
	{
		string seen = null;
		bool finished = false, continued = false, aborted = false;
		var entered = new ManualResetEvent (false);
		var thread = new Thread (() => {
			try {
				try {
				} finally {
					entered.Set ();
					while ((Thread.CurrentThread.ThreadState & ThreadState.AbortRequested) == 0)
						Thread.Sleep (1);
					seen = CatchThrown ();
					finished = true;
				}
				Thread.Sleep (1);
				continued = true;
			} catch (ThreadAbortException) {
				aborted = true;
				Thread.ResetAbort ();
			}
		});
		thread.Start ();
		entered.WaitOne ();
		thread.Abort ();
		thread.Join ();
		Check ("exception of the hook in a finally block", "ApplicationException", () => seen);
		Check ("end of the finally block", true, () => finished);
		Check ("abort after the finally block", "True False", () => aborted + " " + continued);
	}

	static void test_exceptions ()
	{
		Install (true);
		Watch (Method ("Thrown"));
		throw_exception = true;
		for (int i = 0; i < 2; ++i) {
			Check ("exception of the hook " + i, "ApplicationException hook", () => {
				try { return Thrown (5); } catch (Exception e) { return e.GetType ().Name + " " + e.Message; }
			});
		}
		test_abort ();
		throw_exception = false;
		read_null = true;
		/* It ends the process with .NET Framework on x64 */
		int count = IntPtr.Size == 4 || GetModuleHandleW ("clr.dll") == IntPtr.Zero ? 20 : 0;
		for (int i = 0; i < count; ++i) {
			Check ("null reference in the hook " + i, "NullReferenceException", () => {
				try { return Thrown (5); } catch (Exception e) { return e.GetType ().Name; }
			});
		}
		read_null = false;
		Check ("exception of the hook calls", 3 + count, () => calls);
		int value = 0;
		var watch = System.Diagnostics.Stopwatch.StartNew ();
		var thread = new Thread (() => value = Thrown (5));
		thread.Start ();
		thread.Join ();
		Check ("other thread after the exception", 4, () => value);
		Check ("other thread does not wait", true, () => watch.ElapsedMilliseconds < 900);
		Watch (Method ("AfterThrown"));
		Check ("after the exception", 4, () => AfterThrown (5));
		Check ("after the exception calls", 1, () => calls);
	}

	static int Main ()
	{
		if (Environment.OSVersion.Platform != PlatformID.Win32NT) {
			Console.WriteLine ("skipped: needs Windows and an installed clrjit.dll");
			return 0;
		}

		Check ("loaded at startup", true, () => GetModuleHandleW ("clrjit.dll") != IntPtr.Zero);
		if (LoadLibraryW ("clrjit.dll") == IntPtr.Zero) {
			Console.WriteLine ("FAILED: no clrjit.dll");
			return 1;
		}
		Check ("directory", Environment.GetEnvironmentVariable ("SystemRoot").ToLowerInvariant () + @"\microsoft.net\framework" + (IntPtr.Size == 8 ? "64" : "") + @"\v4.0.30319\clrjit.dll", () => {
			var name = new StringBuilder (400);
			GetModuleFileNameW (GetModuleHandleW ("clrjit.dll"), name, 400);
			return name.ToString ().ToLowerInvariant ();
		});

		jit = getJit ();
		Check ("same object", jit, () => getJit ());
		Check ("version", new Guid ("d609bed1-7831-49fc-bd49-b6f054dd4d46"), () => {
			Guid id;
			Slot<GetVersionIdentifier> (jit, 4) (jit, out id);
			return id;
		});

		original = *(IntPtr *)*(IntPtr *)jit;
		call_original = (CompileMethod)Marshal.GetDelegateForFunctionPointer (original, typeof (CompileMethod));
		hook = Hook;
		get_eh = ReplacedEHInfo;
		seen_info = (byte *)Marshal.AllocHGlobal (INFO_SIZE);
		new_table = Marshal.AllocHGlobal (SLOT_COUNT * IntPtr.Size);
		foreach (string name in new string [] { "Hook", "ReplacedEHInfo", "Install" })
			RuntimeHelpers.PrepareMethod (Method (name).MethodHandle);
		RuntimeHelpers.PrepareDelegate (call_original);
		RuntimeHelpers.PrepareDelegate (hook);
		RuntimeHelpers.PrepareDelegate (get_eh);
		{
			/* Compile what Hook () needs before it is installed */
			byte *info = stackalloc byte [INFO_SIZE];
			IntPtr entry;
			int size;
			int unused;
			Marshal.GetFunctionPointerForDelegate (get_eh);
			Slot<GetMethodDefFromMethod> (jit, 1);
			Slot<GetMethodName> (jit, 1);
			Slot<GetArchitecture> (jit, 1);
			Slot<GetJitFlags> (jit, 1);
			eh_clause = new int [6];
			int *clause = stackalloc int [6];
			ReplacedEHInfo (IntPtr.Zero, IntPtr.Zero, 0, clause);
			VirtualProtect ((IntPtr)info, (IntPtr)4, 4, out unused);
			Marshal.PtrToStringAnsi (IntPtr.Zero);
			entry = IntPtr.Zero;
			size = (int)entry;
		}

		target = (IntPtr)(-1);
		Install (true);
		test_info ();
		test_code ();
		test_handlers ();
		test_errors ();
		test_kinds ();
		test_prepare ();
		test_class_initializer ();
		test_module_initializer ();
		Install (true);
		test_nested ();
		test_missing_types ();
		test_exceptions ();
		Install (false);
		Watch (Method ("Removed"));
		Check ("removed", 4, () => Removed (5));
		Check ("removed calls", 0, () => calls);

		Console.WriteLine ("{0} checks, {1} failures", checks, failures);
		return failures;
	}
}

class Failure : Exception { }
