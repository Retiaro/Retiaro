// The basic blocks of a method can be in any order: a backward branch can have values on the stack.
.assembly extern mscorlib {}
.assembly 'il-block-order' {}
.module 'il-block-order.exe'

.class public auto ansi C extends [mscorlib]System.Object
{
	// The branches to the last instruction leave a different number of values
	.method public static int32 small_and_refused () cil managed
	{
		ldc.i4.0
		brtrue A
		ldc.i4.1
	A:
		ldc.i4.1
		ret
	}

	.method public static int32 back_with_value () cil managed noinlining
	{
		.maxstack 8
		br A
	B:
		ldc.i4.2
		add
		ldc.i4 42
		ceq
		ret
	A:
		ldc.i4 40
		br B
	}

	.method public static int32 back_with_condition () cil managed noinlining
	{
		.maxstack 8
		br A
	B:
		ldc.i4 7
		ceq
		ret
	A:
		ldc.i4 7
		ldc.i4.1
		brtrue B
		pop
		ldc.i4.0
		ret
	}

	.method public static int32 loop_after_jump () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0)
		br Start
	End:
		ldc.i4 55
		ceq
		ret
	Loop:
		ldloc.0
		add
		ldloc.0
		ldc.i4.1
		sub
		stloc.0
		ldloc.0
		brtrue Loop
		br End
	Start:
		ldc.i4 10
		stloc.0
		ldc.i4.0
		br Loop
	}

	.method public static int32 try_after_jump () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0)
		br Start
	End:
		ldloc.0
		add
		ldc.i4 12
		ceq
		ret
	Start:
		.try
		{
			ldnull
			throw
		}
		catch [mscorlib]System.NullReferenceException
		{
			pop
			ldc.i4 5
			stloc.0
			leave Next
		}
	Next:
		ldc.i4 7
		br End
	}

	.method public static int32 object_on_stack () cil managed noinlining
	{
		.maxstack 8
		br A
	B:
		callvirt instance int32 [mscorlib]System.String::get_Length ()
		ldc.i4.3
		ceq
		ret
	A:
		ldstr "abc"
		br B
	}

	// Nothing can reach these instructions, so their operands do not matter
	.method public static int32 dead_code_without_values () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0, int32 V_1, int32 V_2, int32 V_3, int32 V_4, int32 V_5)
		br A
		add
		pop
		stloc 5
	A:
		ldc.i4.1
		ret
	}

	// This one is not valid for .NET Framework either
	.method public static int32 different_depth () cil managed noinlining
	{
		.maxstack 8
		ldc.i4.0
		brtrue A
		ldc.i4.1
	A:
		ldc.i4.1
		ret
	}

	.method public static int32 back_different_depth () cil managed noinlining
	{
		.maxstack 8
		br A
	B:
		ret
	A:
		ldc.i4.1
		ldc.i4.1
		ldc.i4.1
		brtrue B
		pop
		br B
	}

	// The endfilter has to stay at the end of the filter
	.method public static int32 filter_with_blocks () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0, int32 V_1)
		ldc.i4.1
		stloc.1
		.try
		{
			ldnull
			throw
		}
		filter
		{
			br A
		B:
			pop
			ldloc.1
			brtrue C
			ldc.i4.0
			br D
		A:
			br B
		C:
			ldc.i4.1
		D:
			endfilter
		}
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

	// The JIT can inline the other method, but it is never called
	.method public static int32 call_to_refused_method () cil managed noinlining
	{
		.maxstack 8
		.locals init (int32 V_0)
		ldloc.0
		brfalse A
		call int32 C::small_and_refused ()
		ret
	A:
		ldc.i4.1
		ret
	}

	.method public static int32 endfilter_outside () cil managed noinlining
	{
		.maxstack 8
		ldc.i4.1
		endfilter
		ldc.i4.1
		ret
	}

	.method public static int32 branch_to_middle () cil managed noinlining
	{
		.maxstack 8
		br 6
		ldc.i4 0
		ldc.i4.1
		ret
	}

	.method public static int32 Main () cil managed
	{
		.entrypoint
		.maxstack 8
		call int32 C::back_with_value ()
		ldc.i4.1
		beq OK1
		ldc.i4 1
		ret
	OK1:
		call int32 C::back_with_condition ()
		ldc.i4.1
		beq OK2
		ldc.i4 2
		ret
	OK2:
		call int32 C::loop_after_jump ()
		ldc.i4.1
		beq OK3
		ldc.i4 3
		ret
	OK3:
		call int32 C::try_after_jump ()
		ldc.i4.1
		beq OK4
		ldc.i4 4
		ret
	OK4:
		call int32 C::object_on_stack ()
		ldc.i4.1
		beq OK5
		ldc.i4 5
		ret
	OK5:
		call int32 C::dead_code_without_values ()
		ldc.i4.1
		beq OK6
		ldc.i4 6
		ret
	OK6:
		.try
		{
			call int32 C::different_depth ()
			pop
			leave BAD7
		}
		catch [mscorlib]System.InvalidProgramException
		{
			pop
			leave OK7
		}
	BAD7:
		ldc.i4 7
		ret
	OK7:
		.try
		{
			call int32 C::back_different_depth ()
			pop
			leave BAD8
		}
		catch [mscorlib]System.InvalidProgramException
		{
			pop
			leave OK8
		}
	BAD8:
		ldc.i4 8
		ret
	OK8:
		call int32 C::filter_with_blocks ()
		ldc.i4.1
		beq OK9
		ldc.i4 9
		ret
	OK9:
		call int32 C::call_to_refused_method ()
		ldc.i4.1
		beq OK10
		ldc.i4 10
		ret
	OK10:
		.try
		{
			call int32 C::endfilter_outside ()
			pop
			leave BAD11
		}
		catch [mscorlib]System.InvalidProgramException
		{
			pop
			leave OK11
		}
	BAD11:
		ldc.i4 11
		ret
	OK11:
		.try
		{
			call int32 C::branch_to_middle ()
			pop
			leave BAD12
		}
		catch [mscorlib]System.InvalidProgramException
		{
			pop
			leave OK12
		}
	BAD12:
		ldc.i4 12
		ret
	OK12:
		ldc.i4.0
		ret
	}
}
