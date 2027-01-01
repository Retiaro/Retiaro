/* Types used by missing-field-type.cs. The test runs with a version of the library without them. */
using System;
using System.Runtime.InteropServices;

public class Present {
}

#if WITH_MISSING_TYPES
public class MissingClass {
	public int N = 7;
}

public struct MissingStruct {
	public int N;
}

public enum MissingEnum {
	One = 1
}

public interface IMissing {
}

public class MissingBase {
}

public class MissingGeneric<T> {
}

public delegate int MissingDelegate (int i);

public class MissingOuter1 {
	public class Nested {
	}
}

public class MissingOuter2 {
	public class Nested {
	}
}

[StructLayout (LayoutKind.Sequential)]
public class MissingLayout {
	public int A = 1, B = 2, C = 3, D = 4;
}
#endif
