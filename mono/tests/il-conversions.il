// Values whose type is not the one of the place where they are stored. .NET Framework converts them.
.assembly extern mscorlib {}
.assembly 'il-conversions' {}
.module 'il-conversions.exe'

.assembly extern System.Numerics
{
	.ver 4:0:0:0
	.publickeytoken = (B7 7A 5C 56 19 34 E0 89)
}

.class public sequential ansi sealed One<T> extends [mscorlib]System.ValueType
{
	.field public !0 a
}

.class public sequential ansi sealed Two<T> extends [mscorlib]System.ValueType
{
	.field public !0 a
	.field public !0 b
}

.class public explicit ansi sealed Mixed extends [mscorlib]System.ValueType
{
	.field [0] public object a
	.field [8] public int64 b
	.field [16] public int64 c
}

.class public sequential ansi sealed S extends [mscorlib]System.ValueType
{
	.field public int64 a
	.field public int32 b
}

.class public sequential ansi sealed Large extends [mscorlib]System.ValueType
{
	.size 20000
	.field public int32 a
}

.class public sequential ansi sealed Larger extends [mscorlib]System.ValueType
{
	.size 30000
	.field public int32 a
}

.class public auto ansi C extends [mscorlib]System.Object
{
	.field public static valuetype Large large
	.field public static valuetype S s
	.field public static valuetype [System.Numerics]System.Numerics.Vector4 v4
	.field public static int32 si4
	.field public static int64 si8
	.field public static float32 sr4
	.field public static float64 sr8
	.field public int32 i4
	.field public valuetype One<string> one
	.field public object obj

	.method public hidebysig specialname rtspecialname instance void .ctor () cil managed
	{
		ldarg.0
		call instance void [mscorlib]System.Object::.ctor ()
		ret
	}

	.method public static int32 int_from_long (int64 a) cil managed noinlining
	{
		ldarg.0
		ret
	}

	.method public static !!U& cast_ref<T,U> (!!T& a) cil managed noinlining
	{
		ldarg.0
		ret
	}

	.method public static void number_to_reference () cil managed noinlining
	{
		.maxstack 8
		.locals init (class C V_0)
		newobj instance void C::.ctor ()
		stloc.0
		ldsflda valuetype S C::s
		ldc.i8 1
		stfld int64 S::a
		ldloc.0
		ldsfld valuetype S C::s
		stfld valuetype One<string> C::one
		call void [mscorlib]System.GC::Collect ()
		ldloc.0
		call void [mscorlib]System.GC::KeepAlive (object)
		ret
	}

	.method public static int32 int_from_large (valuetype Large a) cil managed noinlining
	{
		ldarga.s a
		ldfld int32 Large::a
		ret
	}

	.method public static int32 pass_large () cil managed noinlining
	{
		ldsflda valuetype Large C::large
		ldc.i4.7
		stfld int32 Large::a
		ldsfld valuetype Large C::large
		call int32 C::int_from_large (valuetype Large)
		ret
	}

	.method public static int32 shared_struct<T> () cil managed noinlining
	{
		ldc.r8 1.0
		call valuetype [mscorlib]System.TimeSpan [mscorlib]System.TimeSpan::FromSeconds (float64)
		ldfld int64 S::a
		ldc.i8 10000000
		ceq
		ret
	}

	// These are valid
	.method public static int32 static_float_from_double () cil managed noinlining
	{
		.maxstack 8
		ldc.r8 1.5
		stsfld float32 C::sr4
		ldsfld float32 C::sr4
		ldc.r4 1.5
		ceq
		ret
	}

	.method public static int32 static_double_from_float () cil managed noinlining
	{
		.maxstack 8
		ldc.r4 1.5
		stsfld float64 C::sr8
		ldsfld float64 C::sr8
		ldc.r8 1.5
		ceq
		ret
	}

	.method public static int32 stobj_float_from_double () cil managed noinlining
	{
		.maxstack 8
		.locals init (float32 V_0)
		ldloca V_0
		ldc.r8 2.5
		stobj [mscorlib]System.Single
		ldloc.0
		ldc.r4 2.5
		ceq
		ret
	}

	.method public static int32 brtrue_float () cil managed noinlining
	{
		.maxstack 8
		.locals init (float32 V_0)
		ldloc.0
		brtrue BAD
		ldc.r4 0.5
		brfalse BAD
		ldc.r4 0.5
		brtrue A
	BAD:
		ldc.i4.0
		ret
	A:
		ldc.i4.1
		ret
	}

	.method public static int32 brtrue_double () cil managed noinlining
	{
		.maxstack 8
		ldc.r8 0.0
		brtrue BAD
		ldc.r8 -0.5
		brfalse BAD
		ldc.r8 -0.5
		brtrue A
	BAD:
		ldc.i4.0
		ret
	A:
		ldc.i4.1
		ret
	}

	.method public static int32 sub_ovf_native_int () cil managed noinlining
	{
		.maxstack 8
		.locals init (native int V_0)
		ldc.i4.1
		conv.i
		stloc.0
		ldc.i4 0x80000001
		ldloc.0
		sub.ovf
		conv.i8
		ldc.i8 -2147483648
		ceq
		ret
	}

	// These are not valid, but .NET Framework accepts them
	.method public static int32 field_from_long () cil managed noinlining
	{
		.maxstack 8
		newobj instance void C::.ctor ()
		dup
		ldc.i8 0x500000007
		stfld int32 C::i4
		ldfld int32 C::i4
		ldc.i4.7
		ceq
		ret
	}

	.method public static int32 static_from_long () cil managed noinlining
	{
		.maxstack 8
		ldc.i8 0x500000007
		stsfld int32 C::si4
		ldsfld int32 C::si4
		ldc.i4.7
		ceq
		ret
	}

	.method public static int32 static_long_from_int () cil managed noinlining
	{
		.maxstack 8
		ldc.i4 7
		stsfld int64 C::si8
		ldsfld int64 C::si8
		conv.i4
		ldc.i4.7
		ceq
		ret
	}

	.method public static int32 local_from_long () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0)
		ldc.i8 0x500000007
		stloc.0
		ldloc.0
		ldc.i4.7
		ceq
		ret
	}

	.method public static int32 return_from_long () cil managed noinlining
	{
		.maxstack 8
		ldc.i8 0x500000007
		call int32 C::int_from_long (int64)
		ldc.i4.7
		ceq
		ret
	}

	.method public static int32 object_from_native_int () cil managed noinlining
	{
		.maxstack 8
		.locals init (object V_0, native int V_1)
		ldstr "abc"
		stloc.1
		ldloc.1
		stloc.0
		ldloc.0
		callvirt instance string [mscorlib]System.Object::ToString ()
		ldstr "abc"
		call bool [mscorlib]System.String::op_Equality (string, string)
		ret
	}

	.method public static int32 reference_to_another_type () cil managed noinlining
	{
		.maxstack 8
		.locals init (int64 V_0)
		ldc.i8 0x500000007
		stloc.0
		ldloca V_0
		call !!1& C::cast_ref<int64, int32> (!!0&)
		ldind.i4
		ldc.i4.7
		ceq
		ret
	}

	// These have no useful result, but .NET Framework accepts them, and they must not crash
	.method public static int32 unused_int_or_float () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0, float32 V_1)
		ldloc.0
		brtrue A
		ldc.i4.1
		br B
	A:
		ldloc.1
	B:
		pop
		ldc.i4.1
		ret
	}

	.method public static int32 unused_int_from_float () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0, float32 V_1)
		ldloc.1
		stloc.0
		ldc.i4.1
		ret
	}

	.method public static int32 field_of_another_struct () cil managed noinlining
	{
		.maxstack 8
		ldc.r8 1.0
		call valuetype [mscorlib]System.TimeSpan [mscorlib]System.TimeSpan::FromSeconds (float64)
		ldfld int32 S::b
		pop
		ldc.i4.1
		ret
	}

	.method public static int32 shift_by_address () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0)
		ldloca.s V_0
		dup
		shr
		pop
		ldc.i4.1
		ret
	}

	.method public static int32 divide_by_address () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0)
		ldloca.s V_0
		dup
		div
		conv.i4
		ret
	}

	.method public static int32 compare_address () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0)
		ldc.i4.1
		ldc.i4.0
		ldloca.s V_0
		ldc.i4.0
		conv.i
		cgt.un
		sub
		pop
		ret
	}

	.method public static int32 large_struct () cil managed noinlining
	{
		.maxstack 8
		ldsflda valuetype Large C::large
		ldc.i4.5
		stfld int32 Large::a
		ldsfld valuetype Large C::large
		ldfld int32 Larger::a
		ldc.i4.5
		ceq
		ret
	}

	.method public static int32 large_struct_to_local () cil managed noinlining
	{
		.maxstack 8
		.locals init (valuetype Larger V_0)
		ldsflda valuetype Large C::large
		ldc.i4.5
		stfld int32 Large::a
		ldsfld valuetype Large C::large
		stloc.0
		ldloca V_0
		ldfld int32 Larger::a
		ldc.i4.5
		ceq
		ret
	}

	.method public static int32 struct_in_shared_code () cil managed noinlining
	{
		.maxstack 8
		call int32 C::shared_struct<string> ()
		ret
	}

	.method public static int32 initobj_of_a_class () cil managed noinlining
	{
		.maxstack 8
		.locals init (valuetype S V_0)
		ldloca.s V_0
		initobj C
		ldc.i4.1
		ret
	}

	.method public static int32 delegate_with_a_struct () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0)
		ldloc.0
		brfalse A
		ldsfld valuetype Large C::large
		ldftn int32 C::brtrue_double ()
		newobj instance void class [mscorlib]System.Func`1<int32>::.ctor (object, native int)
		pop
	A:
		ldc.i4.1
		ret
	}

	.method public static int32 struct_to_vector () cil managed noinlining
	{
		.maxstack 8
		ldsflda valuetype S C::s
		ldc.i8 0x400000003F800000
		stfld int64 S::a
		ldsfld valuetype S C::s
		stsfld valuetype [System.Numerics]System.Numerics.Vector4 C::v4
		ldsflda valuetype [System.Numerics]System.Numerics.Vector4 C::v4
		ldfld float32 [System.Numerics]System.Numerics.Vector4::Y
		ldc.r4 2.0
		ceq
		ret
	}

	// The garbage collector must ignore it
	.method public static int32 int_in_object_field () cil managed noinlining
	{
		.maxstack 8
		.locals init (class C V_0)
		newobj instance void C::.ctor ()
		stloc.0
		ldloc.0
		ldc.i4 0x5A5A5A5A
		stfld object C::obj
		call void [mscorlib]System.GC::Collect ()
		ldloc.0
		call void [mscorlib]System.GC::KeepAlive (object)
		ldc.i4.1
		ret
	}

	.method public static int32 struct_with_other_references () cil managed noinlining
	{
		.maxstack 8
		.locals init (valuetype Mixed V_0, valuetype Two<string> V_1)
		ldloca V_0
		ldstr "reference"
		stfld object Mixed::a
		ldloca V_1
		ldloc.0
		stobj valuetype Two<string>
		call void [mscorlib]System.GC::Collect ()
		ldloca V_1
		ldfld !0 valuetype Two<string>::a
		ldstr "reference"
		ceq
		ldloca V_1
		ldfld !0 valuetype Two<string>::b
		ldnull
		ceq
		and
		ret
	}

	.method public static int32 address_of_object_from_field () cil managed noinlining
	{
		.maxstack 8
		.locals init (class C V_0, object V_1, native int V_2)
		newobj instance void C::.ctor ()
		stloc.0
		ldloc.0
		ldflda object C::obj
		conv.i
		ldloca V_0
		ldind.i
		sub
		stloc.2
		ldloca V_1
		ldloc.0
		ldflda object C::obj
		ldloc.2
		sub
		stobj object
		call void [mscorlib]System.GC::Collect ()
		ldloc.1
		ldloc.0
		ceq
		ret
	}

	.method public static int32 address_of_object_from_field_ovf () cil managed noinlining
	{
		.maxstack 8
		.locals init (class C V_0, object V_1, int32 V_2)
		newobj instance void C::.ctor ()
		stloc.0
		ldloc.0
		ldflda object C::obj
		conv.i
		ldloca V_0
		ldind.i
		sub
		conv.i4
		stloc.2
		ldloca V_1
		ldloc.0
		ldflda object C::obj
		ldloc.2
		sub.ovf.un
		stobj object
		call void [mscorlib]System.GC::Collect ()
		ldloc.1
		ldloc.0
		ceq
		ret
	}

	// It can also be refused, but the garbage collector must not crash
	.method public static int32 number_instead_of_reference () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0)
		.try
		{
			call void C::number_to_reference ()
			ldc.i4.1
			stloc.0
			leave E
		}
		catch [mscorlib]System.InvalidProgramException
		{
			pop
			ldc.i4.1
			stloc.0
			leave E
		}
	E:
		ldloc.0
		ret
	}

	// The 64 bit version of Mono refuses it
	.method public static int32 large_argument () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0)
		.try
		{
			call int32 C::pass_large ()
			ldc.i4.7
			ceq
			stloc.0
			leave E
		}
		catch [mscorlib]System.InvalidProgramException
		{
			pop
			ldc.i4.1
			stloc.0
			leave E
		}
	E:
		ldloc.0
		ret
	}

	// These are refused
	.method public static int32 struct_as_int () cil managed noinlining
	{
		.maxstack 8
		ldsfld valuetype [mscorlib]System.DateTime [mscorlib]System.DateTime::MinValue
		neg
		pop
		ldc.i4.1
		ret
	}

	.method public static int32 struct_of_another_size () cil managed noinlining
	{
		.maxstack 8
		.locals init (valuetype [mscorlib]System.Guid V_0)
		ldsfld valuetype [mscorlib]System.TimeSpan [mscorlib]System.TimeSpan::MaxValue
		stloc.0
		ldloca V_0
		call instance int64 [mscorlib]System.TimeSpan::get_Ticks ()
		ldc.i8 0x7fffffffffffffff
		ceq
		ret
	}

	.method public static int32 jmp_to_other_arguments () cil managed noinlining
	{
		.maxstack 8
		jmp int32 C::int_from_long (int64)
	}

	.method public static int32 struct_as_address () cil managed noinlining
	{
		.maxstack 8
		ldsfld valuetype [mscorlib]System.DateTime [mscorlib]System.DateTime::MinValue
		ldind.i4
		ret
	}

	.method public static int32 tail_call_without_ret () cil managed noinlining
	{
		.maxstack 8
		tail.
		call int32 C::brtrue_double ()
		pop
		ldc.i4.1
		ret
	}

	// The message about the missing method is thrown even if the call is never run
	.method public static int32 box_and_missing_method () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0)
		ldloc.0
		brfalse A
		ldc.i4.1
		box [mscorlib]System.Int32
		call void [mscorlib]System.Console::missing (object)
	A:
		ldc.i4.1
		ret
	}

	.method public static int32 unknown_type_parameter () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0)
		ldloc.0
		brfalse A
		ldc.i4.1
		newarr !!0
		pop
	A:
		ldc.i4.1
		ret
	}

	.method public static int32 Main () cil managed
	{
		.entrypoint
		.maxstack 8
		call int32 C::static_float_from_double ()
		ldc.i4.1
		beq OK1
		ldc.i4 1
		ret
	OK1:
		call int32 C::static_double_from_float ()
		ldc.i4.1
		beq OK2
		ldc.i4 2
		ret
	OK2:
		call int32 C::stobj_float_from_double ()
		ldc.i4.1
		beq OK3
		ldc.i4 3
		ret
	OK3:
		call int32 C::brtrue_float ()
		ldc.i4.1
		beq OK4
		ldc.i4 4
		ret
	OK4:
		call int32 C::brtrue_double ()
		ldc.i4.1
		beq OK5
		ldc.i4 5
		ret
	OK5:
		call int32 C::sub_ovf_native_int ()
		ldc.i4.1
		beq OK6
		ldc.i4 6
		ret
	OK6:
		call int32 C::field_from_long ()
		ldc.i4.1
		beq OK7
		ldc.i4 7
		ret
	OK7:
		call int32 C::static_from_long ()
		ldc.i4.1
		beq OK8
		ldc.i4 8
		ret
	OK8:
		call int32 C::static_long_from_int ()
		ldc.i4.1
		beq OK9
		ldc.i4 9
		ret
	OK9:
		call int32 C::local_from_long ()
		ldc.i4.1
		beq OK10
		ldc.i4 10
		ret
	OK10:
		call int32 C::return_from_long ()
		ldc.i4.1
		beq OK11
		ldc.i4 11
		ret
	OK11:
		call int32 C::object_from_native_int ()
		ldc.i4.1
		beq OK12
		ldc.i4 12
		ret
	OK12:
		call int32 C::reference_to_another_type ()
		ldc.i4.1
		beq OK13
		ldc.i4 13
		ret
	OK13:
		call int32 C::unused_int_or_float ()
		ldc.i4.1
		beq OK14
		ldc.i4 14
		ret
	OK14:
		call int32 C::unused_int_from_float ()
		ldc.i4.1
		beq OK15
		ldc.i4 15
		ret
	OK15:
		call int32 C::field_of_another_struct ()
		ldc.i4.1
		beq OK16
		ldc.i4 16
		ret
	OK16:
		call int32 C::shift_by_address ()
		ldc.i4.1
		beq OK17
		ldc.i4 17
		ret
	OK17:
		call int32 C::divide_by_address ()
		ldc.i4.1
		beq OK18
		ldc.i4 18
		ret
	OK18:
		call int32 C::compare_address ()
		ldc.i4.1
		beq OK19
		ldc.i4 19
		ret
	OK19:
		call int32 C::large_struct ()
		ldc.i4.1
		beq OK20
		ldc.i4 20
		ret
	OK20:
		call int32 C::large_struct_to_local ()
		ldc.i4.1
		beq OK21
		ldc.i4 21
		ret
	OK21:
		call int32 C::struct_in_shared_code ()
		ldc.i4.1
		beq OK22
		ldc.i4 22
		ret
	OK22:
		call int32 C::initobj_of_a_class ()
		ldc.i4.1
		beq OK23
		ldc.i4 23
		ret
	OK23:
		call int32 C::delegate_with_a_struct ()
		ldc.i4.1
		beq OK24
		ldc.i4 24
		ret
	OK24:
		call int32 C::struct_to_vector ()
		ldc.i4.1
		beq OK25
		ldc.i4 25
		ret
	OK25:
		call int32 C::int_in_object_field ()
		ldc.i4.1
		beq OK26
		ldc.i4 26
		ret
	OK26:
		call int32 C::number_instead_of_reference ()
		ldc.i4.1
		beq OK27
		ldc.i4 27
		ret
	OK27:
		call int32 C::large_argument ()
		ldc.i4.1
		beq OK28
		ldc.i4 28
		ret
	OK28:
		.try
		{
			call int32 C::struct_as_int ()
			pop
			leave BAD29
		}
		catch [mscorlib]System.InvalidProgramException
		{
			pop
			leave OK29
		}
	BAD29:
		ldc.i4 29
		ret
	OK29:
		call int32 C::struct_of_another_size ()
		ldc.i4.1
		beq OK30
		ldc.i4 30
		ret
	OK30:
		.try
		{
			call int32 C::jmp_to_other_arguments ()
			pop
			leave BAD31
		}
		catch [mscorlib]System.InvalidProgramException
		{
			pop
			leave OK31
		}
	BAD31:
		ldc.i4 31
		ret
	OK31:
		.try
		{
			call int32 C::struct_as_address ()
			pop
			leave BAD32
		}
		catch [mscorlib]System.InvalidProgramException
		{
			pop
			leave OK32
		}
	BAD32:
		ldc.i4 32
		ret
	OK32:
		.try
		{
			call int32 C::tail_call_without_ret ()
			pop
			leave BAD33
		}
		catch [mscorlib]System.InvalidProgramException
		{
			pop
			leave OK33
		}
	BAD33:
		ldc.i4 33
		ret
	OK33:
		.try
		{
			call int32 C::box_and_missing_method ()
			pop
			leave BAD34
		}
		catch [mscorlib]System.MissingMethodException
		{
			pop
			leave OK34
		}
	BAD34:
		ldc.i4 34
		ret
	OK34:
		.try
		{
			call int32 C::unknown_type_parameter ()
			pop
			leave BAD35
		}
		catch [mscorlib]System.Exception
		{
			pop
			leave OK35
		}
	BAD35:
		ldc.i4 35
		ret
	OK35:
		call int32 C::struct_with_other_references ()
		ldc.i4.1
		beq OK36
		ldc.i4 36
		ret
	OK36:
		call int32 C::address_of_object_from_field ()
		ldc.i4.1
		beq OK37
		ldc.i4 37
		ret
	OK37:
		call int32 C::address_of_object_from_field_ovf ()
		ldc.i4.1
		beq OK38
		ldc.i4 38
		ret
	OK38:
		ldc.i4.0
		ret
	}
}
