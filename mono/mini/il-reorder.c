/**
 * \file
 * Rewrite a method body in an order that method-to-ir.c can translate
 *
 * method_to_ir () reads the IL from the first byte to the last one. It has to know the depth of
 * the evaluation stack when it gets to an instruction, so it follows ECMA-335 III.1.7.5: the stack
 * is empty after an unconditional branch, unless an earlier instruction branches there. It also
 * reads instructions which can't be reached.
 *
 * .NET Framework follows the branches instead. It doesn't care about the order of the
 * basic blocks, it never looks at the stack in code which can't be reached, and it doesn't
 * follow the side of a conditional branch which is never taken when the condition is made of
 * constants. Programs which went through an obfuscator depend on this.
 *
 * The functions here do the same walk. The result has only the basic blocks which can be reached,
 * each of them after a block which branches to it. This is used after method_to_ir () refused a
 * method, so it costs nothing for the others.
 *
 * Licensed under the MIT license. See LICENSE file in the project root for full license information.
 */

#include <config.h>
#include <glib.h>
#include <string.h>
#include <mono/metadata/class-internals.h>
#include <mono/metadata/loader-internals.h>
#include <mono/metadata/metadata-internals.h>
#include <mono/metadata/mono-endian.h>
#include <mono/metadata/opcodes.h>
#include <mono/utils/mono-error-internals.h>
#include "mini.h"

#ifndef DISABLE_JIT

#define NONE ((guint32)-1)
/* Give up after this many steps in the loops whose time is not proportional to the size of the method */
#define MAX_WORK 50000000
#define MAX_NESTING 512

enum {
	/* An instruction starts here */
	IL_START = 1,
	/* A basic block starts here */
	IL_BLOCK = 2
};

/* What is known about a stack slot */
typedef enum {
	VAL_UNKNOWN,
	VAL_I4,
	VAL_I8,
	VAL_R8,
	VAL_NULL,
	/* The result of a comparison of constants */
	VAL_BOOL,
	VAL_LOCAL,
	VAL_ARG
} ValueKind;

typedef struct {
	ValueKind kind;
	/* The number of the variable for VAL_LOCAL and VAL_ARG */
	gint64 i;
	double r;
} Value;

typedef enum {
	/* Continues with FALL */
	END_FALL,
	/* br, continues with TARGET */
	END_BR,
	/* A conditional branch to TARGET or FALL */
	END_COND,
	/* A conditional branch on constants which always goes to TARGET. Removes POPS values */
	END_FOLDED,
	END_SWITCH,
	END_LEAVE,
	/* Never continues: ret, throw, ... */
	END_STOP
} EndKind;

typedef struct {
	/* Offsets in the original IL */
	guint32 start, last, end;
	/* Offsets in the original IL of the next blocks */
	guint32 fall, target;
	/* Offset in the new IL */
	guint32 new_start;
	int depth;
	int region;
	guint8 kind;
	guint8 pops;
	guint8 emitted;
} Block;

typedef struct {
	guint32 start, end;
	int parent;
	/* For a filter and its handler: the two regions which have to stay together */
	int filter, handler;
	/* The blocks of the region, as indexes in the new order */
	guint32 first, last;
	gboolean emitted;
} Region;

typedef struct {
	MonoMethod *method;
	MonoGenericContext *context;
	MonoMethodHeader *header;
	MonoMethodSignature *sig;
	const guint8 *code;
	guint32 size;
	gboolean fold;

	guint8 *flags;
	/* Indexed by offset, 1 + index in blocks */
	guint32 *block_at;
	/* Of Block */
	GArray *blocks;
	/* Of guint32, blocks which were not read yet */
	GArray *pending;
	/* Of guint32, blocks in their new order */
	GArray *order;
	gboolean *clause_live;
	int *clause_try, *clause_handler, *clause_filter;
	/* Of Region */
	GArray *regions;
	/* How many times a block follows another one */
	guint32 edges;
	Value *stack;
	/* How many entries of the stack might be set */
	int stack_used;
	/* Steps done, see MAX_WORK */
	guint64 work;
	/* Set when some code which method_to_ir () compiles was left out */
	gboolean folded;
} Reorder;

#define BLOCK(ctx,i) (&g_array_index ((ctx)->blocks, Block, (i)))
#define REGION(ctx,i) (&g_array_index ((ctx)->regions, Region, (i)))

static const struct { gint8 pops, pushes; } stack_effect [ ] = {
#define Push0 (0)
#define Pop0 (0)
#define Push1 (1)
#define Pop1 (1)
#define PushI (1)
#define PopI (1)
#define PushI8 (1)
#define PopI8 (1)
#define PushRef (1)
#define PopRef (1)
#define PushR4 (1)
#define PopR4 (1)
#define PushR8 (1)
#define PopR8 (1)
#define VarPush (-1)
#define VarPop (-1)
#define OPDEF(name, str, pops, pushes, param, param_constant, a, b, c, flow) { pops, pushes },
#include "mono/cil/opcode.def"
#undef OPDEF
#undef Push0
#undef Pop0
#undef Push1
#undef Pop1
#undef PushI
#undef PopI
#undef PushI8
#undef PopI8
#undef PushRef
#undef PopRef
#undef PushR4
#undef PopR4
#undef PushR8
#undef PopR8
#undef VarPush
#undef VarPop
};

/*
 * decode:
 *
 *   Return the size of the instruction at OFFSET, or 0 if there is none. OP is set to
 * MonoOpcodeEnum_Invalid for an undefined instruction which .NET Framework skips in code that
 * can't be reached.
 */
static guint32
decode (Reorder *ctx, guint32 offset, MonoOpcodeEnum *op)
{
	const guint8 *ip = ctx->code + offset;
	guint32 left = ctx->size - offset;
	guint32 prefix = 0;
	guint32 size, n;

	*op = MonoOpcodeEnum_Invalid;

	if (ip [0] == 0xfe) {
		if (left < 2 || ip [1] > 0x25)
			return 0;
		if (ip [1] > MONO_CEE_UNUSED70 - MONO_CEE_ARGLIST)
			return 2;
		*op = (MonoOpcodeEnum)(MONO_CEE_ARGLIST + ip [1]);
		prefix = 1;
	} else if (ip [0] >= 0xf8) {
		return 0;
	} else if (ip [0] >= 0xf0) {
		/* 0xf0 is MONO_CUSTOM_PREFIX, which is only for wrappers */
		return 1;
	} else {
		*op = (MonoOpcodeEnum)ip [0];
	}

	switch (mono_opcodes [*op].argument) {
	case MonoInlineNone:
		size = 1;
		break;
	case MonoShortInlineVar:
	case MonoShortInlineI:
	case MonoShortInlineBrTarget:
		size = 2;
		break;
	case MonoInlineVar:
		size = 3;
		break;
	case MonoInlineR:
	case MonoInlineI8:
		size = 9;
		break;
	case MonoInlineSwitch:
		if (left < 5)
			return 0;
		n = read32 (ip + 1);
		if (n > (left - 5) / 4)
			return 0;
		size = 5 + n * 4;
		break;
	default:
		size = 5;
		break;
	}
	size += prefix;

	return size <= left ? size : 0;
}

/* The target of the branch of SIZE bytes at OFFSET. This can be outside of the method. */
static gint64
branch_target (Reorder *ctx, guint32 offset, guint32 size, MonoOpcodeEnum op)
{
	const guint8 *next = ctx->code + offset + size;
	gint32 delta = mono_opcodes [op].argument == MonoShortInlineBrTarget ? (gint8)next [-1] : (gint32)read32 (next - 4);

	return (gint64)offset + size + delta;
}

static guint32
switch_target (Reorder *ctx, Block *block, guint32 i)
{
	return block->end + (gint32)read32 (ctx->code + block->last + 5 + i * 4);
}

static guint32
switch_count (Reorder *ctx, Block *block)
{
	return read32 (ctx->code + block->last + 1);
}

static gboolean
mark_block (Reorder *ctx, gint64 offset)
{
	if (offset < 0 || offset >= ctx->size)
		return FALSE;
	ctx->flags [offset] |= IL_BLOCK;
	return TRUE;
}

static gboolean
never_continues (MonoOpcodeEnum op)
{
	switch (op) {
	case MONO_CEE_RET:
	case MONO_CEE_THROW:
	case MONO_CEE_RETHROW:
	case MONO_CEE_ENDFINALLY:
	case MONO_CEE_ENDFILTER:
	case MONO_CEE_JMP:
		return TRUE;
	default:
		return FALSE;
	}
}

/*
 * mini_get_filter_end:
 *
 *   Return the end of the filter which contains the instruction before OFFSET, or 0 when it is not in
 * a filter. .NET Framework only accepts endfilter there, also in code which can't be reached.
 */
guint32
mini_get_filter_end (MonoMethodHeader *header, guint32 offset)
{
	MonoExceptionClause *nearest = NULL;

	for (guint i = 0; i < header->num_clauses; ++i) {
		MonoExceptionClause *clause = &header->clauses [i];

		if ((clause->flags & MONO_EXCEPTION_CLAUSE_FILTER) &&
			(offset > clause->data.filter_offset && offset <= clause->handler_offset) &&
			(!nearest || (clause->data.filter_offset < nearest->data.filter_offset)))
			nearest = clause;
	}
	return nearest ? nearest->handler_offset : 0;
}

/*
 * find_blocks:
 *
 *   Read the whole method, also the code which can't be reached, and find where the instructions
 * and the basic blocks start. .NET Framework refuses the same methods at this point.
 */
static gboolean
find_blocks (Reorder *ctx)
{
	guint32 offset = 0, size, i;
	int num_args = ctx->sig->param_count + ctx->sig->hasthis;
	gboolean continues = TRUE;
	MonoOpcodeEnum op;

	while (offset < ctx->size) {
		size = decode (ctx, offset, &op);
		if (!size)
			return FALSE;
		ctx->flags [offset] |= IL_START;
		continues = TRUE;

		if (op != MonoOpcodeEnum_Invalid) {
			const guint8 *next = ctx->code + offset + size;

			switch (mono_opcodes [op].argument) {
			case MonoShortInlineBrTarget:
			case MonoInlineBrTarget:
				if (!mark_block (ctx, branch_target (ctx, offset, size, op)))
					return FALSE;
				ctx->flags [offset + size] |= IL_BLOCK;
				continues = mono_opcodes [op].flow_type != MONO_FLOW_BRANCH;
				break;
			case MonoInlineSwitch:
				for (i = 0; i < (size - 5) / 4; ++i) {
					if (!mark_block (ctx, (gint64)offset + size + (gint32)read32 (ctx->code + offset + 5 + i * 4)))
						return FALSE;
				}
				ctx->flags [offset + size] |= IL_BLOCK;
				break;
			default:
				break;
			}

			switch (op) {
			case MONO_CEE_LDARGA_S:
				if (next [-1] >= num_args)
					return FALSE;
				break;
			case MONO_CEE_LDARGA:
				if (read16 (next - 2) >= num_args)
					return FALSE;
				break;
			case MONO_CEE_LDLOCA_S:
				if (next [-1] >= ctx->header->num_locals)
					return FALSE;
				break;
			case MONO_CEE_LDLOCA:
				if (read16 (next - 2) >= ctx->header->num_locals)
					return FALSE;
				break;
			case MONO_CEE_ENDFILTER: {
				guint32 filter_end = mini_get_filter_end (ctx->header, offset + size);

				if (filter_end && filter_end != offset + size)
					return FALSE;
				break;
			}
			default:
				break;
			}

			if (never_continues (op)) {
				ctx->flags [offset + size] |= IL_BLOCK;
				continues = FALSE;
			}
		}
		offset += size;
	}

	if (continues)
		return FALSE;

	/* The end of the method is a valid end for a region */
	ctx->flags [ctx->size] |= IL_START;

	for (i = 0; i < ctx->header->num_clauses; ++i) {
		MonoExceptionClause *clause = &ctx->header->clauses [i];
		guint64 try_end = (guint64)clause->try_offset + clause->try_len;
		guint64 handler_end = (guint64)clause->handler_offset + clause->handler_len;

		if (!clause->try_len || !clause->handler_len || try_end > ctx->size || handler_end > ctx->size)
			return FALSE;
		ctx->flags [clause->try_offset] |= IL_BLOCK;
		ctx->flags [try_end] |= IL_BLOCK;
		ctx->flags [clause->handler_offset] |= IL_BLOCK;
		ctx->flags [handler_end] |= IL_BLOCK;
		if (clause->flags == MONO_EXCEPTION_CLAUSE_FILTER) {
			if (clause->data.filter_offset >= clause->handler_offset)
				return FALSE;
			ctx->flags [clause->data.filter_offset] |= IL_BLOCK;
		}
	}

	/* No branch into the middle of an instruction */
	for (offset = 0; offset <= ctx->size; ++offset) {
		if (ctx->flags [offset] == IL_BLOCK)
			return FALSE;
	}

	return TRUE;
}

/* Add the block at OFFSET to the ones to read. The stack always has the same depth there. */
static gboolean
reach_block (Reorder *ctx, guint32 offset, int depth)
{
	Block block;
	guint32 index = ctx->block_at [offset];

	if (index)
		return BLOCK (ctx, index - 1)->depth == depth;

	memset (&block, 0, sizeof (block));
	block.start = offset;
	block.fall = block.target = NONE;
	block.depth = depth;
	index = ctx->blocks->len;
	g_array_append_val (ctx->blocks, block);
	g_array_append_val (ctx->pending, index);
	ctx->block_at [offset] = index + 1;
	return TRUE;
}

static gboolean
add_work (Reorder *ctx, guint64 steps)
{
	ctx->work += steps;
	return ctx->work <= MAX_WORK;
}

static gboolean
in_range (guint32 offset, guint32 start, guint32 end)
{
	return offset >= start && offset < end;
}

/*
 * follow:
 *
 *   Follow an edge from the instruction at FROM to the block at TO. Exception regions can only be
 * entered at the start of a try block and left with leave.
 */
static gboolean
follow (Reorder *ctx, guint32 from, guint32 to, int depth, gboolean leave)
{
	int i;

	ctx->edges ++;
	if (!add_work (ctx, ctx->header->num_clauses))
		return FALSE;

	for (i = 0; i < ctx->header->num_clauses; ++i) {
		MonoExceptionClause *clause = &ctx->header->clauses [i];
		guint32 try_end = clause->try_offset + clause->try_len;
		guint32 handler_end = clause->handler_offset + clause->handler_len;
		guint32 handler_start = clause->flags == MONO_EXCEPTION_CLAUSE_FILTER ? clause->data.filter_offset : clause->handler_offset;
		gboolean from_in = in_range (from, clause->try_offset, try_end);
		gboolean to_in = in_range (to, clause->try_offset, try_end);

		if (to_in && !from_in && (to != clause->try_offset || depth))
			return FALSE;
#if TARGET_SIZEOF_VOID_P == 8
		if (from_in && !to_in && !leave)
			return FALSE;
#else
		/* The 32 bit .NET Framework doesn't ask for a leave */
		if (from_in && !to_in && !leave && depth)
			return FALSE;
#endif
		/* Also the start of a try block which is reached by a loop */
		if (to == clause->try_offset && depth)
			return FALSE;

		from_in = in_range (from, handler_start, handler_end);
		to_in = in_range (to, handler_start, handler_end);
		if (to_in && !from_in)
			return FALSE;
		if (from_in && !to_in && !leave)
			return FALSE;
		if (from_in && to_in && in_range (from, handler_start, clause->handler_offset) != in_range (to, handler_start, clause->handler_offset))
			return FALSE;
	}

	return reach_block (ctx, to, depth);
}

/* A handler can be reached as soon as something in its try block can */
static gboolean
reach_handlers (Reorder *ctx, guint32 offset)
{
	int i;

	if (!add_work (ctx, ctx->header->num_clauses))
		return FALSE;

	for (i = 0; i < ctx->header->num_clauses; ++i) {
		MonoExceptionClause *clause = &ctx->header->clauses [i];

		if (ctx->clause_live [i] || !in_range (offset, clause->try_offset, clause->try_offset + clause->try_len))
			continue;
		ctx->clause_live [i] = TRUE;
		if (clause->flags == MONO_EXCEPTION_CLAUSE_FILTER && !reach_block (ctx, clause->data.filter_offset, 1))
			return FALSE;
		if (!reach_block (ctx, clause->handler_offset, clause->flags == MONO_EXCEPTION_CLAUSE_FINALLY || clause->flags == MONO_EXCEPTION_CLAUSE_FAULT ? 0 : 1))
			return FALSE;
	}
	return TRUE;
}

/* The number of values that a call takes and leaves */
static gboolean
call_effect (Reorder *ctx, MonoOpcodeEnum op, guint32 token, int *pops, int *pushes)
{
	ERROR_DECL (error);
	MonoMethodSignature *sig;

	if (op == MONO_CEE_CALLI) {
		sig = mini_get_signature (ctx->method, token, ctx->context, error);
	} else {
		MonoMethod *cmethod = mini_get_method (NULL, ctx->method, token, NULL, ctx->context);

		if (!cmethod)
			return FALSE;
		if (ctx->method->wrapper_type != MONO_WRAPPER_NONE)
			sig = mono_method_signature_checked (cmethod, error);
		else
			sig = mono_method_get_signature_checked (cmethod, m_class_get_image (ctx->method->klass), token, ctx->context, error);
	}
	if (!sig || !is_ok (error)) {
		mono_error_cleanup (error);
		return FALSE;
	}

	*pops = sig->param_count;
	if (op == MONO_CEE_NEWOBJ) {
		*pushes = 1;
	} else {
		*pops += sig->hasthis ? 1 : 0;
		/* The address of the function */
		*pops += op == MONO_CEE_CALLI ? 1 : 0;
		*pushes = sig->ret->type == MONO_TYPE_VOID && !sig->ret->byref ? 0 : 1;
	}
	return TRUE;
}

/* Whenever loading a variable of this type twice gives values which are always equal */
static gboolean
is_comparable (MonoType *type)
{
	if (type->byref)
		return TRUE;
	switch (mini_get_underlying_type (type)->type) {
	case MONO_TYPE_R4:
	case MONO_TYPE_R8:
	case MONO_TYPE_VALUETYPE:
	case MONO_TYPE_TYPEDBYREF:
	case MONO_TYPE_GENERICINST:
	case MONO_TYPE_VAR:
	case MONO_TYPE_MVAR:
		return FALSE;
	default:
		return TRUE;
	}
}

/*
 * compare_constants:
 *
 *   Compute the result of the comparison OP, which is the long form of a branch or one of the ceq
 * family. Return FALSE if it is not known.
 */
static gboolean
compare_constants (MonoOpcodeEnum op, const Value *a, const Value *b, gboolean *result)
{
	gboolean less, equal, unordered = FALSE, un = FALSE;

	if (a->kind != b->kind)
		return FALSE;

	switch (op) {
	case MONO_CEE_BGE_UN:
	case MONO_CEE_BGT_UN:
	case MONO_CEE_BLE_UN:
	case MONO_CEE_BLT_UN:
	case MONO_CEE_BNE_UN:
	case MONO_CEE_CGT_UN:
	case MONO_CEE_CLT_UN:
		un = TRUE;
		break;
	default:
		break;
	}

	switch (a->kind) {
	case VAL_I4:
		equal = a->i == b->i;
		less = un ? (guint32)a->i < (guint32)b->i : a->i < b->i;
		break;
	case VAL_I8:
		equal = a->i == b->i;
		less = un ? (guint64)a->i < (guint64)b->i : a->i < b->i;
		break;
	case VAL_R8:
		equal = a->r == b->r;
		less = a->r < b->r;
		unordered = a->r != a->r || b->r != b->r;
		break;
	case VAL_NULL:
		equal = TRUE;
		less = FALSE;
		break;
	case VAL_LOCAL:
	case VAL_ARG:
		if (a->i != b->i)
			return FALSE;
		equal = TRUE;
		less = FALSE;
		break;
	default:
		return FALSE;
	}

	if (unordered) {
		*result = un;
		return TRUE;
	}

	switch (op) {
	case MONO_CEE_BEQ:
	case MONO_CEE_CEQ:
		*result = equal;
		break;
	case MONO_CEE_BNE_UN:
		*result = !equal;
		break;
	case MONO_CEE_BGE:
	case MONO_CEE_BGE_UN:
		*result = !less;
		break;
	case MONO_CEE_BGT:
	case MONO_CEE_BGT_UN:
	case MONO_CEE_CGT:
	case MONO_CEE_CGT_UN:
		*result = !less && !equal;
		break;
	case MONO_CEE_BLE:
	case MONO_CEE_BLE_UN:
		*result = less || equal;
		break;
	case MONO_CEE_BLT:
	case MONO_CEE_BLT_UN:
	case MONO_CEE_CLT:
	case MONO_CEE_CLT_UN:
		*result = less;
		break;
	default:
		return FALSE;
	}
	return TRUE;
}

/* The long form of a branch instruction */
static MonoOpcodeEnum
long_branch (MonoOpcodeEnum op)
{
	if (op >= MONO_CEE_BR_S && op <= MONO_CEE_BLT_UN_S)
		return (MonoOpcodeEnum)(op + MONO_CEE_BR - MONO_CEE_BR_S);
	return op == MONO_CEE_LEAVE_S ? MONO_CEE_LEAVE : op;
}

/*
 * fold_branch:
 *
 *   Check if the conditional branch OP always goes the same way. This has to know the same
 * constants as .NET Framework, which does not look through arithmetic, conversions and switch.
 */
static gboolean
fold_branch (MonoOpcodeEnum op, const Value *top, gboolean *taken)
{
	const Value *value = top - 1;
	gboolean is_true;

	if (op != MONO_CEE_BRTRUE && op != MONO_CEE_BRFALSE)
		return compare_constants (op, top - 2, top - 1, taken);

	switch (value->kind) {
	case VAL_I4:
	case VAL_I8:
	case VAL_BOOL:
		is_true = value->i != 0;
		break;
	case VAL_R8:
		/* Neither of them branches for a NaN */
		if (value->r != value->r) {
			*taken = FALSE;
			return TRUE;
		}
		is_true = value->r != 0;
		break;
	case VAL_NULL:
		is_true = FALSE;
		break;
	default:
		return FALSE;
	}
	*taken = is_true == (op == MONO_CEE_BRTRUE);
	return TRUE;
}

/*
 * track_value:
 *
 *   Set what is known about the value that the instruction OP leaves. TOP is the first free slot
 * before the instruction.
 */
static void
track_value (Reorder *ctx, MonoOpcodeEnum op, const guint8 *next, Value *top, int pops, int pushes)
{
	Value value;
	gboolean result, is_load = TRUE;
	Value *slot;

	memset (&value, 0, sizeof (value));

	if (op >= MONO_CEE_LDC_I4_M1 && op <= MONO_CEE_LDC_I4_8) {
		value.kind = VAL_I4;
		value.i = (int)op - (int)MONO_CEE_LDC_I4_0;
	} else if (op >= MONO_CEE_LDLOC_0 && op <= MONO_CEE_LDLOC_3) {
		value.kind = VAL_LOCAL;
		value.i = op - MONO_CEE_LDLOC_0;
	} else if (op >= MONO_CEE_LDARG_0 && op <= MONO_CEE_LDARG_3) {
		value.kind = VAL_ARG;
		value.i = op - MONO_CEE_LDARG_0;
	} else {
		switch (op) {
		case MONO_CEE_NOP:
		case MONO_CEE_POP:
			break;
		case MONO_CEE_LDC_I4_S:
			value.kind = VAL_I4;
			value.i = (gint8)next [-1];
			break;
		case MONO_CEE_LDC_I4:
			value.kind = VAL_I4;
			value.i = (gint32)read32 (next - 4);
			break;
		case MONO_CEE_LDC_I8:
			value.kind = VAL_I8;
			value.i = (gint64)read64 (next - 8);
			break;
		case MONO_CEE_LDC_R4: {
			float f;
			readr4 (next - 4, &f);
			value.kind = VAL_R8;
			value.r = f;
			break;
		}
		case MONO_CEE_LDC_R8:
			value.kind = VAL_R8;
			readr8 (next - 8, &value.r);
			break;
		case MONO_CEE_LDNULL:
			value.kind = VAL_NULL;
			break;
		case MONO_CEE_LDLOC_S:
			value.kind = VAL_LOCAL;
			value.i = next [-1];
			break;
		case MONO_CEE_LDLOC:
			value.kind = VAL_LOCAL;
			value.i = read16 (next - 2);
			break;
		case MONO_CEE_LDARG_S:
			value.kind = VAL_ARG;
			value.i = next [-1];
			break;
		case MONO_CEE_LDARG:
			value.kind = VAL_ARG;
			value.i = read16 (next - 2);
			break;
		case MONO_CEE_DUP:
			value = top [-1];
#if TARGET_SIZEOF_VOID_P == 8
			/* The 64 bit .NET Framework saves the value to a temporary, so it doesn't see the constant */
			if (value.kind != VAL_LOCAL && value.kind != VAL_ARG)
				value.kind = VAL_UNKNOWN;
#endif
			top [-1] = value;
			top [0] = value;
			return;
		case MONO_CEE_SIZEOF: {
			MonoClass *klass = mini_get_class (ctx->method, read32 (next - 4), ctx->context);
			int align;

			if (klass && !mono_class_has_failure (klass) && !mono_class_is_open_constructed_type (m_class_get_byval_arg (klass))) {
				value.kind = VAL_I4;
				value.i = mono_type_size (m_class_get_byval_arg (klass), &align);
			}
			break;
		}
		case MONO_CEE_CEQ:
		case MONO_CEE_CGT:
		case MONO_CEE_CGT_UN:
		case MONO_CEE_CLT:
		case MONO_CEE_CLT_UN:
			if (compare_constants (op, top - 2, top - 1, &result)) {
				/* The 32 bit .NET Framework only uses the result for a branch */
				value.kind = TARGET_SIZEOF_VOID_P == 8 ? VAL_I4 : VAL_BOOL;
				value.i = result;
			}
			break;
		default:
			is_load = FALSE;
			break;
		}
	}

	if (value.kind == VAL_LOCAL && (value.i >= ctx->header->num_locals || !is_comparable (ctx->header->locals [value.i])))
		value.kind = VAL_UNKNOWN;
	if (value.kind == VAL_ARG) {
		int n = (int)value.i - ctx->sig->hasthis;
		if (n >= ctx->sig->param_count || (n >= 0 && !is_comparable (ctx->sig->params [n])))
			value.kind = VAL_UNKNOWN;
	}

	/* Anything else might change a variable */
	if (!is_load) {
		add_work (ctx, top - ctx->stack);
		for (slot = ctx->stack; slot < top; ++slot) {
			if (slot->kind == VAL_LOCAL || slot->kind == VAL_ARG)
				slot->kind = VAL_UNKNOWN;
		}
	}
	if (pushes)
		top [-pops] = value;
}

/* Read the block INDEX and add the blocks which follow it */
static gboolean
read_block (Reorder *ctx, guint32 index)
{
	/* reach_block () can move the array, so work on a copy */
	Block block = *BLOCK (ctx, index);
	int depth = block.depth, max_stack = ctx->header->max_stack;
	guint32 offset = block.start, size, i;
	gboolean prefix = FALSE, taken;

	if (depth > max_stack)
		return FALSE;
	if (!reach_handlers (ctx, offset) || !add_work (ctx, ctx->stack_used))
		return FALSE;
	memset (ctx->stack, 0, sizeof (Value) * ctx->stack_used);
	ctx->stack_used = depth;

	for (;;) {
		MonoOpcodeEnum op, branch;
		const guint8 *next;
		int pops, pushes;

		if (offset != block.start && (ctx->flags [offset] & IL_BLOCK)) {
			/* A prefix belongs to the instruction after it */
			if (prefix || offset == ctx->size)
				return FALSE;
			block.kind = END_FALL;
			block.last = block.end = offset;
			block.fall = offset;
			if (!follow (ctx, block.start, offset, depth, FALSE))
				return FALSE;
			break;
		}

		size = decode (ctx, offset, &op);
		g_assert (size);
		if (op == MonoOpcodeEnum_Invalid || !add_work (ctx, 0))
			return FALSE;
		next = ctx->code + offset + size;
		prefix = mono_opcodes [op].flow_type == MONO_FLOW_META || op == MONO_CEE_NO_;

		pops = stack_effect [op].pops;
		pushes = stack_effect [op].pushes;
		switch (op) {
		case MONO_CEE_CALL:
		case MONO_CEE_CALLVIRT:
		case MONO_CEE_CALLI:
		case MONO_CEE_NEWOBJ:
			if (!call_effect (ctx, op, read32 (next - 4), &pops, &pushes))
				return FALSE;
			break;
		case MONO_CEE_RET:
			pops = ctx->sig->ret->type == MONO_TYPE_VOID && !ctx->sig->ret->byref ? 0 : 1;
			pushes = 0;
			if (depth != pops)
				return FALSE;
			break;
		case MONO_CEE_JMP:
			if (depth)
				return FALSE;
			break;
		default:
			break;
		}
		if (pops < 0 || pushes < 0 || depth < pops || depth - pops + pushes > max_stack)
			return FALSE;

		block.last = offset;
		block.end = offset + size;

		if (op == MONO_CEE_SWITCH) {
			guint32 n = switch_count (ctx, &block);

			block.kind = END_SWITCH;
			block.fall = block.end;
			depth -= pops;
			if (block.fall == ctx->size || !follow (ctx, offset, block.fall, depth, FALSE))
				return FALSE;
			for (i = 0; i < n; ++i) {
				if (!follow (ctx, offset, switch_target (ctx, &block, i), depth, FALSE))
					return FALSE;
			}
			break;
		}

		if (mono_opcodes [op].argument == MonoShortInlineBrTarget || mono_opcodes [op].argument == MonoInlineBrTarget) {
			branch = long_branch (op);
			block.target = (guint32)branch_target (ctx, offset, size, op);

			if (branch == MONO_CEE_BR) {
				block.kind = END_BR;
				if (!follow (ctx, offset, block.target, depth, FALSE))
					return FALSE;
			} else if (branch == MONO_CEE_LEAVE) {
				block.kind = END_LEAVE;
				if (!follow (ctx, offset, block.target, 0, TRUE))
					return FALSE;
			} else {
				if (block.end == ctx->size)
					return FALSE;
				if (ctx->fold && fold_branch (branch, ctx->stack + depth, &taken)) {
					block.kind = END_FOLDED;
					block.pops = pops;
					if (!taken)
						block.target = block.end;
					ctx->folded = TRUE;
				} else {
					block.kind = END_COND;
					block.fall = block.end;
				}
				depth -= pops;
				if (block.fall != NONE && !follow (ctx, offset, block.fall, depth, FALSE))
					return FALSE;
				if (!follow (ctx, offset, block.target, depth, FALSE))
					return FALSE;
			}
			break;
		}

		if (never_continues (op)) {
			block.kind = END_STOP;
			break;
		}

		track_value (ctx, op, next, ctx->stack + depth, pops, pushes);
		depth += pushes - pops;
		ctx->stack_used = MAX (ctx->stack_used, depth);
		offset += size;
	}

	*BLOCK (ctx, index) = block;
	return TRUE;
}

static int
add_region (Reorder *ctx, guint32 start, guint32 end)
{
	Region region;
	guint32 i;

	for (i = 0; i < ctx->regions->len; ++i) {
		if (REGION (ctx, i)->start == start && REGION (ctx, i)->end == end)
			return i;
	}
	memset (&region, 0, sizeof (region));
	region.start = start;
	region.end = end;
	region.parent = region.filter = region.handler = -1;
	g_array_append_val (ctx->regions, region);
	return ctx->regions->len - 1;
}

/* Build the tree of the exception regions. The first region is the whole method. */
static gboolean
find_regions (Reorder *ctx)
{
	guint32 i, j;

	add_region (ctx, 0, ctx->size);
	for (i = 0; i < ctx->header->num_clauses; ++i) {
		MonoExceptionClause *clause = &ctx->header->clauses [i];
		guint32 handler_end = clause->handler_offset + clause->handler_len;

		if (!ctx->clause_live [i])
			continue;
		if (!add_work (ctx, ctx->regions->len * 4))
			return FALSE;
		ctx->clause_try [i] = add_region (ctx, clause->try_offset, clause->try_offset + clause->try_len);
		ctx->clause_handler [i] = add_region (ctx, clause->handler_offset, handler_end);
		if (clause->flags == MONO_EXCEPTION_CLAUSE_FILTER) {
			int both = add_region (ctx, clause->data.filter_offset, handler_end);

			ctx->clause_filter [i] = add_region (ctx, clause->data.filter_offset, clause->handler_offset);
			REGION (ctx, both)->filter = ctx->clause_filter [i];
			REGION (ctx, both)->handler = ctx->clause_handler [i];
		}
	}

	/* This is also enough for order_region () */
	if (!add_work (ctx, (guint64)ctx->regions->len * (ctx->regions->len + ctx->blocks->len + ctx->edges + ctx->header->num_clauses)))
		return FALSE;

	/* The parent is the smallest region around */
	for (i = 1; i < ctx->regions->len; ++i) {
		Region *region = REGION (ctx, i);

		for (j = 0; j < ctx->regions->len; ++j) {
			Region *other = REGION (ctx, j);

			if (i == j || other->end <= region->start || other->start >= region->end)
				continue;
			if (other->start <= region->start && other->end >= region->end) {
				if (region->parent == -1 || other->end - other->start < REGION (ctx, region->parent)->end - REGION (ctx, region->parent)->start)
					region->parent = j;
			} else if (!(region->start <= other->start && region->end >= other->end)) {
				/* They overlap */
				return FALSE;
			}
		}
	}

	for (i = 0; i < ctx->blocks->len; ++i) {
		Block *block = BLOCK (ctx, i);

		for (j = 1; j < ctx->regions->len; ++j) {
			Region *region = REGION (ctx, j), *best = REGION (ctx, block->region);

			if (in_range (block->start, region->start, region->end) && region->end - region->start < best->end - best->start)
				block->region = j;
		}
	}
	return TRUE;
}

/* Push the blocks after BLOCK, the best one to put next comes last */
static void
push_successors (Reorder *ctx, GArray *stack, Block *block)
{
	guint32 i;

	if (block->kind == END_SWITCH) {
		for (i = switch_count (ctx, block); i > 0; --i) {
			guint32 target = switch_target (ctx, block, i - 1);
			g_array_append_val (stack, target);
		}
	}
	if (block->target != NONE)
		g_array_append_val (stack, block->target);
	if (block->fall != NONE)
		g_array_append_val (stack, block->fall);
}

static gboolean
ends_with_endfilter (Reorder *ctx, Block *block)
{
	const guint8 *code = ctx->header->code;

	return block->kind == END_STOP && block->end - block->start >= 2 && code [block->end - 2] == 0xFE && code [block->end - 1] == 0x11;
}

/*
 * order_region:
 *
 *   Put the blocks of a region one after the other. This goes depth first, so that a block comes
 * after one of the blocks which branch to it. The regions inside have to stay in one piece, so
 * they are done in one go when the first of their blocks comes. A filter ends with its endfilter.
 */
static gboolean
order_region (Reorder *ctx, int index, int nesting)
{
	Region *region = REGION (ctx, index);
	GArray *stack;
	gboolean res = FALSE, is_filter = FALSE;
	guint32 i, end_filter = NONE;

	if (nesting > MAX_NESTING || region->emitted)
		return FALSE;
	region->emitted = TRUE;
	region->first = ctx->order->len;

	if (region->filter != -1) {
		if (!order_region (ctx, region->filter, nesting + 1) || !order_region (ctx, region->handler, nesting + 1))
			return FALSE;
		region->last = ctx->order->len;
		return TRUE;
	}

	for (i = 0; i < ctx->header->num_clauses; ++i) {
		if (ctx->clause_live [i] && ctx->header->clauses [i].flags == MONO_EXCEPTION_CLAUSE_FILTER && ctx->clause_filter [i] == index)
			is_filter = TRUE;
	}

	/* The offsets of blocks */
	stack = g_array_new (FALSE, FALSE, sizeof (guint32));
	g_array_append_val (stack, region->start);

	while (stack->len) {
		guint32 offset = g_array_index (stack, guint32, stack->len - 1);
		guint32 block_index;
		Block *block;
		int child;

		g_array_set_size (stack, stack->len - 1);
		block_index = ctx->block_at [offset];
		if (!block_index)
			goto done;
		block_index --;
		block = BLOCK (ctx, block_index);
		if (block->emitted)
			continue;

		if (block->region == index) {
			block->emitted = TRUE;
			if (is_filter && ends_with_endfilter (ctx, block)) {
				end_filter = block_index;
				continue;
			}
			g_array_append_val (ctx->order, block_index);
			push_successors (ctx, stack, block);
			continue;
		}

		for (child = block->region; child != -1 && REGION (ctx, child)->parent != index; child = REGION (ctx, child)->parent)
			;
		/* This comes after the current region */
		if (child == -1)
			continue;
		if (!order_region (ctx, child, nesting + 1))
			goto done;

		for (i = ctx->header->num_clauses; i > 0; --i) {
			MonoExceptionClause *clause = &ctx->header->clauses [i - 1];

			if (ctx->clause_live [i - 1] && REGION (ctx, ctx->clause_try [i - 1])->emitted) {
				guint32 start = clause->flags == MONO_EXCEPTION_CLAUSE_FILTER ? clause->data.filter_offset : clause->handler_offset;
				if (!BLOCK (ctx, ctx->block_at [start] - 1)->emitted)
					g_array_append_val (stack, start);
			}
		}
		for (i = REGION (ctx, child)->first; i < REGION (ctx, child)->last; ++i)
			push_successors (ctx, stack, BLOCK (ctx, g_array_index (ctx->order, guint32, i)));
	}

	if (end_filter != NONE)
		g_array_append_val (ctx->order, end_filter);
	region->last = ctx->order->len;
	res = region->last > region->first;
 done:
	g_array_free (stack, TRUE);
	return res;
}

static guint32
new_offset (Reorder *ctx, guint32 offset)
{
	return BLOCK (ctx, ctx->block_at [offset] - 1)->new_start;
}

typedef struct {
	guint8 *code;
	guint32 *offsets;
	guint32 pos;
} Writer;

static void
write_bytes (Writer *w, const guint8 *data, guint32 size, guint32 offset, gboolean moves)
{
	guint32 i;

	for (i = 0; i < size && w->code; ++i) {
		w->code [w->pos + i] = data [i];
		w->offsets [w->pos + i] = moves ? offset + i : offset;
	}
	w->pos += size;
}

static void
write_int (Writer *w, gint32 value, guint32 offset)
{
	guint8 data [4];

	data [0] = value & 0xff;
	data [1] = (value >> 8) & 0xff;
	data [2] = (value >> 16) & 0xff;
	data [3] = (value >> 24) & 0xff;
	write_bytes (w, data, 4, offset, FALSE);
}

static void
write_branch (Reorder *ctx, Writer *w, MonoOpcodeEnum op, guint32 target, guint32 offset)
{
	guint8 code = (guint8)op;

	write_bytes (w, &code, 1, offset, FALSE);
	write_int (w, new_offset (ctx, target) - (w->pos + 4), offset);
}

/* Write all the blocks. This is done once without a buffer, to find where they start. */
static void
write_blocks (Reorder *ctx, Writer *w)
{
	static const guint8 pop = MONO_CEE_POP;
	guint32 i, j, n;

	w->pos = 0;
	for (i = 0; i < ctx->order->len; ++i) {
		Block *block = BLOCK (ctx, g_array_index (ctx->order, guint32, i));
		guint32 next = i + 1 < ctx->order->len ? BLOCK (ctx, g_array_index (ctx->order, guint32, i + 1))->start : NONE;
		guint32 cont = NONE;

		block->new_start = w->pos;
		write_bytes (w, ctx->code + block->start, (block->kind == END_STOP ? block->end : block->last) - block->start, block->start, TRUE);

		switch (block->kind) {
		case END_FALL:
			cont = block->fall;
			break;
		case END_BR:
			cont = block->target;
			break;
		case END_FOLDED:
			for (j = 0; j < block->pops; ++j)
				write_bytes (w, &pop, 1, block->last, FALSE);
			cont = block->target;
			break;
		case END_COND:
			write_branch (ctx, w, long_branch ((MonoOpcodeEnum)ctx->code [block->last]), block->target, block->last);
			cont = block->fall;
			break;
		case END_LEAVE:
			write_branch (ctx, w, MONO_CEE_LEAVE, block->target, block->last);
			break;
		case END_SWITCH: {
			guint32 end;

			n = switch_count (ctx, block);
			write_bytes (w, ctx->code + block->last, 5, block->last, FALSE);
			end = w->pos + n * 4;
			for (j = 0; j < n; ++j)
				write_int (w, new_offset (ctx, switch_target (ctx, block, j)) - end, block->last);
			cont = block->fall;
			break;
		}
		default:
			break;
		}

		/* An empty block would share its offset with the next one */
		if (cont != NONE && (cont != next || w->pos == block->new_start))
			write_branch (ctx, w, MONO_CEE_BR, cont, block->last);
	}
}

static guint32
region_start (Reorder *ctx, int region)
{
	return BLOCK (ctx, g_array_index (ctx->order, guint32, REGION (ctx, region)->first))->new_start;
}

static guint32
region_end (Reorder *ctx, int region, guint32 size)
{
	guint32 last = REGION (ctx, region)->last;

	return last < ctx->order->len ? BLOCK (ctx, g_array_index (ctx->order, guint32, last))->new_start : size;
}

/**
 * mini_reorder_il:
 *
 * Rewrite the body HEADER of METHOD, see the top of this file. If FOLD is set, leave out the code
 * after conditional branches on constants which are never taken. FOLDED is set when there was some.
 *
 * Return NULL if .NET Framework would refuse the method too. Free the result with
 * mini_reordered_il_free ().
 */
MiniReorderedIL*
mini_reorder_il (MonoMethod *method, MonoMethodHeader *header, MonoGenericContext *context, gboolean fold, gboolean *folded)
{
	Reorder reorder, *ctx = &reorder;
	MiniReorderedIL *res = NULL;
	MonoMemPool *mp;
	Writer writer;
	guint32 i;

	*folded = FALSE;
	if (!header->code_size)
		return NULL;

	mp = mono_mempool_new ();
	memset (ctx, 0, sizeof (*ctx));
	ctx->method = method;
	ctx->context = context;
	ctx->header = header;
	ctx->sig = mono_method_signature_internal (method);
	ctx->code = header->code;
	ctx->size = header->code_size;
	ctx->fold = fold;
	ctx->flags = (guint8 *)mono_mempool_alloc0 (mp, ctx->size + 1);
	ctx->block_at = (guint32 *)mono_mempool_alloc0 (mp, sizeof (guint32) * (ctx->size + 1));
	ctx->clause_live = (gboolean *)mono_mempool_alloc0 (mp, sizeof (gboolean) * (header->num_clauses + 1));
	ctx->clause_try = (int *)mono_mempool_alloc0 (mp, sizeof (int) * (header->num_clauses + 1));
	ctx->clause_handler = (int *)mono_mempool_alloc0 (mp, sizeof (int) * (header->num_clauses + 1));
	ctx->clause_filter = (int *)mono_mempool_alloc0 (mp, sizeof (int) * (header->num_clauses + 1));
	ctx->stack = (Value *)mono_mempool_alloc0 (mp, sizeof (Value) * (header->max_stack + 1));
	ctx->blocks = g_array_new (FALSE, FALSE, sizeof (Block));
	ctx->pending = g_array_new (FALSE, FALSE, sizeof (guint32));
	ctx->order = g_array_new (FALSE, FALSE, sizeof (guint32));
	ctx->regions = g_array_new (FALSE, FALSE, sizeof (Region));

	if (!find_blocks (ctx) || !reach_block (ctx, 0, 0))
		goto done;
	while (ctx->pending->len) {
		guint32 index = g_array_index (ctx->pending, guint32, ctx->pending->len - 1);

		g_array_set_size (ctx->pending, ctx->pending->len - 1);
		if (!read_block (ctx, index))
			goto done;
	}

	if (!find_regions (ctx) || !order_region (ctx, 0, 0))
		goto done;
	/* Something which can only be reached in a way that order_region () doesn't know */
	if (ctx->order->len != ctx->blocks->len)
		goto done;

	memset (&writer, 0, sizeof (writer));
	write_blocks (ctx, &writer);

	res = g_new0 (MiniReorderedIL, 1);
	res->mempool = mono_mempool_new ();
	res->code_size = writer.pos;
	res->code = writer.code = (guint8 *)mono_mempool_alloc0 (res->mempool, writer.pos);
	res->il_offsets = writer.offsets = (guint32 *)mono_mempool_alloc0 (res->mempool, sizeof (guint32) * (writer.pos + 1));
	res->il_offsets [writer.pos] = ctx->size;
	write_blocks (ctx, &writer);
	g_assert (writer.pos == res->code_size);

	res->clauses = (MiniReorderedClause *)mono_mempool_alloc0 (res->mempool, sizeof (MiniReorderedClause) * (header->num_clauses + 1));
	for (i = 0; i < header->num_clauses; ++i) {
		MiniReorderedClause *clause = &res->clauses [res->num_clauses];

		if (!ctx->clause_live [i])
			continue;
		clause->index = i;
		clause->try_offset = region_start (ctx, ctx->clause_try [i]);
		clause->try_len = region_end (ctx, ctx->clause_try [i], writer.pos) - clause->try_offset;
		clause->handler_offset = region_start (ctx, ctx->clause_handler [i]);
		clause->handler_len = region_end (ctx, ctx->clause_handler [i], writer.pos) - clause->handler_offset;
		if (header->clauses [i].flags == MONO_EXCEPTION_CLAUSE_FILTER)
			clause->filter_offset = region_start (ctx, ctx->clause_filter [i]);
		res->num_clauses ++;
	}
	*folded = ctx->folded;

 done:
	g_array_free (ctx->blocks, TRUE);
	g_array_free (ctx->pending, TRUE);
	g_array_free (ctx->order, TRUE);
	g_array_free (ctx->regions, TRUE);
	mono_mempool_destroy (mp);
	return res;
}

/**
 * mini_reordered_il_get_header:
 *
 * Return a copy of HEADER with the new code. It shares the types of HEADER, and it is freed with IL.
 */
MonoMethodHeader*
mini_reordered_il_get_header (MiniReorderedIL *il, MonoMethodHeader *header)
{
	MonoMethodHeader *res;
	int i;

	res = (MonoMethodHeader *)mono_mempool_alloc0 (il->mempool, MONO_SIZEOF_METHOD_HEADER + sizeof (gpointer) * header->num_locals);
	memcpy (res, header, MONO_SIZEOF_METHOD_HEADER + sizeof (gpointer) * header->num_locals);
	res->is_transient = FALSE;
	res->code = il->code;
	res->code_size = il->code_size;
	res->num_clauses = il->num_clauses;
	res->clauses = (MonoExceptionClause *)mono_mempool_alloc0 (il->mempool, sizeof (MonoExceptionClause) * (il->num_clauses + 1));
	for (i = 0; i < il->num_clauses; ++i) {
		MiniReorderedClause *from = &il->clauses [i];
		MonoExceptionClause *to = &res->clauses [i];

		*to = header->clauses [from->index];
		to->try_offset = from->try_offset;
		to->try_len = from->try_len;
		to->handler_offset = from->handler_offset;
		to->handler_len = from->handler_len;
		if (to->flags == MONO_EXCEPTION_CLAUSE_FILTER)
			to->data.filter_offset = from->filter_offset;
	}
	return res;
}

void
mini_reordered_il_free (MiniReorderedIL *il)
{
	if (!il)
		return;
	mono_mempool_destroy (il->mempool);
	g_free (il);
}

#else

MONO_EMPTY_SOURCE_FILE (il_reorder);

#endif
