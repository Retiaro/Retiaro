//
// RuntimeHelpers.PrepareMethod () and PrepareDelegate ()
//

using System;
using System.Reflection;
using System.Runtime.CompilerServices;

abstract class Abstract {
	public abstract void M ();
}

class Static {
	static Static () { Tests.log += "cctor "; }
	public static int F () { return 1; }
	public int G () { return 2; }
}

struct Struct {
	static Struct () { Tests.log += "cctor "; }
	public int G () { return 3; }
}

class Generic<T> {
	public static int F () { return typeof (T).Name.Length; }
	public int H<U> () { return 1; }
}

class Tests {
	const BindingFlags All = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

	public static string log;
	static int errors;

	static int Plain () { return 1; }
	static T Id<T> (T value) { return value; }

	static RuntimeMethodHandle Handle (Type type, string name)
	{
		return type.GetMethod (name, All).MethodHandle;
	}

	static void Check (string name, string expected, Action action)
	{
		string result = "ok";

		log = "";
		try {
			action ();
		} catch (Exception e) {
			result = e.GetType ().Name;
		}
		result = (log + result);
		if (result == expected)
			return;
		Console.WriteLine ("FAILED: {0}: {1} instead of {2}", name, result, expected);
		errors++;
	}

	static void Prepare (string name, string expected, RuntimeMethodHandle method, params Type[] args)
	{
		Check (name, expected, () => RuntimeHelpers.PrepareMethod (method, Array.ConvertAll (args, t => t.TypeHandle)));
	}

	static int Main ()
	{
		Check ("method", "ok", () => RuntimeHelpers.PrepareMethod (Handle (typeof (Tests), "Plain")));
		Check ("no method", "ArgumentException", () => RuntimeHelpers.PrepareMethod (default (RuntimeMethodHandle)));
		Check ("null instantiation", "ok", () => RuntimeHelpers.PrepareMethod (Handle (typeof (Tests), "Plain"), null));
		Check ("abstract", "ArgumentNullException", () => RuntimeHelpers.PrepareMethod (Handle (typeof (Abstract), "M")));
		Check ("instance", "cctor ok", () => RuntimeHelpers.PrepareMethod (Handle (typeof (Static), "G")));
		Check ("static", "ok", () => RuntimeHelpers.PrepareMethod (Handle (typeof (Static), "F")));

		Prepare ("useless instantiation", "ArgumentException", Handle (typeof (Tests), "Plain"), typeof (int));
		Check ("generic method", "ArgumentException", () => RuntimeHelpers.PrepareMethod (Handle (typeof (Tests), "Id")));
		Prepare ("generic method, int", "ok", Handle (typeof (Tests), "Id"), typeof (int));
		Prepare ("generic method, string", "ok", Handle (typeof (Tests), "Id"), typeof (string));
		Prepare ("generic method, two types", "ArgumentException", Handle (typeof (Tests), "Id"), typeof (int), typeof (int));
		Check ("generic class", "ArgumentException", () => RuntimeHelpers.PrepareMethod (Handle (typeof (Generic<>), "F")));
		Prepare ("generic class, int", "ok", Handle (typeof (Generic<>), "F"), typeof (int));
		Check ("generic class of int", "ok", () => RuntimeHelpers.PrepareMethod (Handle (typeof (Generic<int>), "F")));
		Prepare ("generic class and method", "ok", Handle (typeof (Generic<>), "H"), typeof (int), typeof (int));
		Prepare ("generic class and method, one type", "ArgumentException", Handle (typeof (Generic<>), "H"), typeof (int));

		Check ("null delegate", "ok", () => RuntimeHelpers.PrepareDelegate (null));
		Check ("delegate", "ok", () => RuntimeHelpers.PrepareDelegate ((Func<int>)Plain));
		Func<int> method = default (Struct).G;
		Check ("delegate of a struct", "cctor ok", () => RuntimeHelpers.PrepareDelegate (method));
		return errors == 0 ? 0 : 1;
	}
}
