/**
 * \file
 * Compile methods through clrjit.dll when an application has replaced its compileMethod ().
 *
 * Applications find the compiler object with getJit () and put their own function in its table.
 * The function can change the IL, then it calls the original one, which comes back here.
 */

#include "config.h"
#include "mini-clrjit.h"

#ifdef MONO_CLRJIT

#include "mini-runtime.h"
#include <mono/clrjit/clrjit.h>
#include <mono/metadata/assembly.h>
#include <mono/metadata/exception-internals.h>
#include <mono/metadata/loader.h>
#include <mono/metadata/image-internals.h>
#include <mono/metadata/mono-endian.h>
#include <mono/metadata/tokentype.h>
#include <mono/utils/mono-logger-internals.h>
#include <mono/utils/mono-error-internals.h>
#include <mono/utils/mono-threads-api.h>
#include <mono/utils/mono-tls-inline.h>

typedef struct {
	const guint8 *clauses;         /* NULL when they come from HEADER */
	gboolean      fat_clauses;
	guint32       num_clauses;
} MethodBody;

/* The ICorJitInfo object. The application only knows TABLE. */
typedef struct _MiniClrJitContext MiniClrJitContext;
struct _MiniClrJitContext {
	const gconstpointer *table;
	MiniClrJitContext   *previous;
	MonoMethod          *method;
	MonoMethod          *definition;
	guint32              opts;
	MonoDomain          *domain;
	MethodBody           body;
	MonoMethodHeader    *header;   /* Of dynamic methods */
	GByteArray          *locals;   /* Of dynamic methods */
	GByteArray          *args;     /* Of dynamic methods */
	void               **class_inst, **method_inst;
	const guint8        *code;
	MonoCompile         *cfg;
	BYTE                *entry;      /* From the replacement */
	gboolean             generating;
	MonoError            error;      /* Why there is no CFG */
	MonoLMF             *lmf;
	void                *catch_buffer [5];
	MonoObject          *exception;  /* Of the replacement */
};

#define CODE_START_SIZE 16

static ClrJit *jit;
static gconstpointer original_compile;
static guint8 original_code [CODE_START_SIZE];

#define SLOT(name, words) SLOT_ ## name,
enum {
	CLRJIT_ICORJITINFO
	SLOT_COUNT
};
#undef SLOT

typedef char clrjit_table_size [SLOT_COUNT == 179 ? 1 : -1];

#define ARGS_0 void *self
#define ARGS_1 ARGS_0, void *a1
#define ARGS_2 ARGS_1, void *a2
#define ARGS_3 ARGS_2, void *a3
#define ARGS_4 ARGS_3, void *a4
#define ARGS_5 ARGS_4, void *a5
#define ARGS_6 ARGS_5, void *a6
#define ARGS_7 ARGS_6, void *a7
#define ARGS_8 ARGS_7, void *a8
#define ARGS_9 ARGS_8, void *a9
#define ARGS_10 ARGS_9, void *a10

static gint64
missing_function (const char *name)
{
	mono_trace (G_LOG_LEVEL_WARNING, MONO_TRACE_AOT, "clrjit: ICorJitInfo::%s () is not implemented", name);
	return 0;
}

#define SLOT(name, words) \
	static gint64 CLRJIT_THISCALL \
	missing_ ## name (ARGS_ ## words) \
	{ \
		return missing_function (#name); \
	}
CLRJIT_ICORJITINFO
#undef SLOT

#define SLOT(name, words) (gconstpointer)missing_ ## name,
static gconstpointer comp_table [] = {
	CLRJIT_ICORJITINFO
};
#undef SLOT

static MonoMethod*
get_definition (MonoMethod *method)
{
	while (method->is_inflated)
		method = ((MonoMethodInflated *)method)->declaring;
	return method;
}

static guint32 CLRJIT_THISCALL
get_method_attribs (void *self, MonoMethod *method)
{
	guint32 res = 0;

	if ((method->flags & METHOD_ATTRIBUTE_MEMBER_ACCESS_MASK) == METHOD_ATTRIBUTE_FAMILY)
		res |= CORINFO_FLG_PROTECTED;
	if (method->flags & METHOD_ATTRIBUTE_STATIC)
		res |= CORINFO_FLG_STATIC;
	if (method->flags & METHOD_ATTRIBUTE_FINAL)
		res |= CORINFO_FLG_FINAL;
	if (method->flags & METHOD_ATTRIBUTE_VIRTUAL)
		res |= CORINFO_FLG_VIRTUAL;
	if (method->flags & METHOD_ATTRIBUTE_ABSTRACT)
		res |= CORINFO_FLG_ABSTRACT;
	if (method->flags & METHOD_ATTRIBUTE_PINVOKE_IMPL)
		res |= CORINFO_FLG_PINVOKE;
	if (method->iflags & METHOD_IMPL_ATTRIBUTE_SYNCHRONIZED)
		res |= CORINFO_FLG_SYNCH;
	if (method->iflags & METHOD_IMPL_ATTRIBUTE_NOINLINING)
		res |= CORINFO_FLG_DONT_INLINE;
	if (method->iflags & METHOD_IMPL_ATTRIBUTE_AGGRESSIVE_INLINING)
		res |= CORINFO_FLG_FORCEINLINE;
	if ((method->flags & METHOD_ATTRIBUTE_SPECIAL_NAME) && (!strcmp (method->name, ".ctor") || !strcmp (method->name, ".cctor")))
		res |= CORINFO_FLG_CONSTRUCTOR;
	return res | CORINFO_FLG_NOSECURITYWRAP;
}

static void CLRJIT_THISCALL
get_eh_info (MiniClrJitContext *self, MonoMethod *method, guint32 index, CORINFO_EH_CLAUSE *clause)
{
	const guint8 *p = self->body.clauses;

	memset (clause, 0, sizeof (CORINFO_EH_CLAUSE));
	if (method != self->method || index >= self->body.num_clauses)
		return;

	if (!p) {
		MonoExceptionClause *ec = &self->header->clauses [index];
		clause->Flags = ec->flags;
		clause->TryOffset = ec->try_offset;
		clause->TryLength = ec->try_len;
		clause->HandlerOffset = ec->handler_offset;
		clause->HandlerLength = ec->handler_len;
		if (ec->flags == MONO_EXCEPTION_CLAUSE_FILTER)
			clause->ClassToken = ec->data.filter_offset;
		else if (ec->flags == MONO_EXCEPTION_CLAUSE_NONE)
			clause->ClassToken = MONO_TOKEN_TYPE_DEF | (index + 1);
	} else if (self->body.fat_clauses) {
		p += index * 24;
		clause->Flags = read32 (p);
		clause->TryOffset = read32 (p + 4);
		clause->TryLength = read32 (p + 8);
		clause->HandlerOffset = read32 (p + 12);
		clause->HandlerLength = read32 (p + 16);
		clause->ClassToken = read32 (p + 20);
	} else {
		p += index * 12;
		clause->Flags = read16 (p);
		clause->TryOffset = read16 (p + 2);
		clause->TryLength = p [4];
		clause->HandlerOffset = read16 (p + 5);
		clause->HandlerLength = p [7];
		clause->ClassToken = read32 (p + 8);
	}
}

static MonoClass* CLRJIT_THISCALL
get_method_class (void *self, MonoMethod *method)
{
	return method->klass;
}

static MonoImage* CLRJIT_THISCALL
get_method_module (void *self, MonoMethod *method)
{
	return m_class_get_image (method->klass);
}

static const char* CLRJIT_THISCALL
get_class_name_from_metadata (void *self, MonoClass *klass, const char **name_space)
{
	if (name_space)
		*name_space = m_class_get_name_space (klass);
	return m_class_get_name (klass);
}

static gint32 CLRJIT_THISCALL
is_value_class (void *self, MonoClass *klass)
{
	return m_class_is_valuetype (klass);
}

static MonoImage* CLRJIT_THISCALL
get_class_module (void *self, MonoClass *klass)
{
	return m_class_get_image (klass);
}

static MonoAssembly* CLRJIT_THISCALL
get_module_assembly (void *self, MonoImage *image)
{
	return image->assembly;
}

static const char* CLRJIT_THISCALL
get_assembly_name (void *self, MonoAssembly *assembly)
{
	return assembly->aname.name;
}

static void* CLRJIT_THISCALL
long_lifetime_malloc (void *self, gsize size)
{
	return g_try_malloc (size);
}

static void CLRJIT_THISCALL
long_lifetime_free (void *self, void *p)
{
	g_free (p);
}

static void* CLRJIT_THISCALL
allocate_array (void *self, guint32 size)
{
	return g_try_malloc (size);
}

static void CLRJIT_THISCALL
free_array (void *self, void *p)
{
	g_free (p);
}

static const gunichar2* CLRJIT_THISCALL
get_jit_time_log_filename (void *self)
{
	return NULL;
}

static guint32 CLRJIT_THISCALL
get_method_def_from_method (void *self, MonoMethod *method)
{
	method = get_definition (method);
	return method->wrapper_type == MONO_WRAPPER_NONE ? method->token : MONO_TOKEN_METHOD_DEF;
}

static const char* CLRJIT_THISCALL
get_method_name (void *self, MonoMethod *method, const char **class_name)
{
	if (class_name)
		*class_name = m_class_get_name (method->klass);
	return method->name;
}

static void* CLRJIT_THISCALL
embed_handle (void *self, void *handle, void **indirection)
{
	if (indirection)
		*indirection = NULL;
	return handle;
}

static void CLRJIT_THISCALL
method_compile_complete (void *self, MonoMethod *method)
{
}

static guint32 CLRJIT_THISCALL
get_expected_target_architecture (void *self)
{
#ifdef TARGET_AMD64
	return IMAGE_FILE_MACHINE_AMD64;
#else
	return IMAGE_FILE_MACHINE_I386;
#endif
}

static guint32 CLRJIT_THISCALL
get_jit_flags (void *self, guint64 *flags, guint32 size)
{
	const guint64 value = (1ull << CORJIT_FLAG_DEBUG_INFO) | (1ull << CORJIT_FLAG_SKIP_VERIFICATION) |
		(1ull << CORJIT_FLAG_FRAMED) | (1ull << CORJIT_FLAG_DESKTOP_QUIRKS);

	memcpy (flags, &value, MIN (size, sizeof (value)));
	return sizeof (value);
}

static void
init_comp_table (void)
{
	comp_table [SLOT_getMethodAttribs] = (gconstpointer)get_method_attribs;
	comp_table [SLOT_getEHinfo] = (gconstpointer)get_eh_info;
	comp_table [SLOT_getMethodClass] = (gconstpointer)get_method_class;
	comp_table [SLOT_getMethodModule] = (gconstpointer)get_method_module;
	comp_table [SLOT_getClassNameFromMetadata] = (gconstpointer)get_class_name_from_metadata;
	comp_table [SLOT_isValueClass] = (gconstpointer)is_value_class;
	comp_table [SLOT_getClassModule] = (gconstpointer)get_class_module;
	comp_table [SLOT_getModuleAssembly] = (gconstpointer)get_module_assembly;
	comp_table [SLOT_getAssemblyName] = (gconstpointer)get_assembly_name;
	comp_table [SLOT_LongLifetimeMalloc] = (gconstpointer)long_lifetime_malloc;
	comp_table [SLOT_LongLifetimeFree] = (gconstpointer)long_lifetime_free;
	comp_table [SLOT_allocateArray] = (gconstpointer)allocate_array;
	comp_table [SLOT_freeArray] = (gconstpointer)free_array;
	comp_table [SLOT_getJitTimeLogFilename] = (gconstpointer)get_jit_time_log_filename;
	comp_table [SLOT_getMethodDefFromMethod] = (gconstpointer)get_method_def_from_method;
	comp_table [SLOT_getMethodName] = (gconstpointer)get_method_name;
	comp_table [SLOT_embedModuleHandle] = (gconstpointer)embed_handle;
	comp_table [SLOT_embedClassHandle] = (gconstpointer)embed_handle;
	comp_table [SLOT_embedMethodHandle] = (gconstpointer)embed_handle;
	comp_table [SLOT_embedFieldHandle] = (gconstpointer)embed_handle;
	comp_table [SLOT_MethodCompileComplete] = (gconstpointer)method_compile_complete;
	comp_table [SLOT_getExpectedTargetArchitecture] = (gconstpointer)get_expected_target_architecture;
	comp_table [SLOT_getJitFlags] = (gconstpointer)get_jit_flags;
}

/* Where compile_original () finds the method which this thread is compiling */
static MiniClrJitContext**
get_current_context (void)
{
	return &mono_tls_get_jit_tls ()->clrjit_context;
}

static MonoMethodHeader*
create_header (MiniClrJitContext *ctx, void *comp, CORINFO_METHOD_INFO *info, MonoError *error)
{
	typedef void (CLRJIT_THISCALL *GetEHInfoFunc) (void *comp, void *method, unsigned int index, CORINFO_EH_CLAUSE *clause);
	GetEHInfoFunc get_eh = (GetEHInfoFunc)(*(gconstpointer **)comp) [SLOT_getEHinfo];
	MonoImage *image = m_class_get_image (ctx->definition->klass);
	guint32 num_locals = info->locals.numArgs;
	const char *ptr = (const char *)info->locals.args;
	MonoGenericContainer *container;
	MonoMethodHeader *header;

	if (!info->ILCode || !info->ILCodeSize || info->ILCodeSize > 0x7ffffff || info->EHcount > 0x7fff) {
		mono_error_set_invalid_program (error, "Common Language Runtime detected an invalid program.");
		return NULL;
	}

	container = mono_method_get_generic_container (ctx->definition);
	if (!container)
		container = mono_class_try_get_generic_container (ctx->definition->klass);

	header = (MonoMethodHeader *)g_malloc0 (MONO_SIZEOF_METHOD_HEADER + num_locals * sizeof (MonoType *) + info->EHcount * sizeof (MonoExceptionClause));
	header->is_transient = TRUE;
	header->code = info->ILCode;
	header->code_size = info->ILCodeSize;
	header->max_stack = MIN (info->maxStack, 0x7fff);
	header->init_locals = (info->options & CORINFO_OPT_INIT_LOCALS) != 0;
	header->num_locals = num_locals;
	header->num_clauses = info->EHcount;
	header->clauses = (MonoExceptionClause *)&header->locals [num_locals];

	for (guint32 i = 0; i < num_locals; ++i) {
		if (ctx->locals && info->locals.pSig == ctx->locals->data && i < ctx->header->num_locals)
			header->locals [i] = mono_metadata_type_dup (NULL, ctx->header->locals [i]);
		else
			header->locals [i] = mono_metadata_parse_type_checked (image, container, 0, TRUE, ptr, &ptr, error);
		goto_if_nok (error, fail);
	}

	for (guint32 i = 0; i < info->EHcount; ++i) {
		MonoExceptionClause *ec = &header->clauses [i];
		CORINFO_EH_CLAUSE clause;

		MONO_ENTER_GC_SAFE;
		get_eh (comp, info->ftn, i, &clause);
		MONO_EXIT_GC_SAFE;

		ec->flags = clause.Flags;
		ec->try_offset = clause.TryOffset;
		ec->try_len = clause.TryLength;
		ec->handler_offset = clause.HandlerOffset;
		ec->handler_len = clause.HandlerLength;
		if (ec->flags == MONO_EXCEPTION_CLAUSE_FILTER) {
			ec->data.filter_offset = clause.ClassToken;
		} else if (ec->flags == MONO_EXCEPTION_CLAUSE_NONE) {
			if (ctx->header) {
				guint32 index = mono_metadata_token_index (clause.ClassToken);
				if (index && index <= ctx->header->num_clauses)
					ec->data.catch_class = ctx->header->clauses [index - 1].data.catch_class;
			} else if (clause.ClassToken) {
				ec->data.catch_class = mono_class_get_checked (image, clause.ClassToken, error);
				goto_if_nok (error, fail);
			}
			if (!ec->data.catch_class)
				ec->data.catch_class = mono_defaults.object_class;
		}
	}
	return header;

fail:
	for (guint32 i = num_locals; i > 0 && !header->locals [i - 1]; --i)
		header->num_locals = i - 1;
	mono_metadata_free_mh (header);
	return NULL;
}

static CORJIT_RESULT
compile_current_method (void *comp, CORINFO_METHOD_INFO *info, BYTE **entry, ULONG *size)
{
	ERROR_DECL (error);
	MiniClrJitContext *ctx = *get_current_context ();
	MonoMethodHeader *header;
	MonoCompile *cfg;

	if (!ctx)
		return CORJIT_INTERNALERROR;

	if (ctx->cfg) {
		/* The code of dynamic methods is registered when it is generated */
		if (ctx->method->dynamic)
			return CORJIT_INTERNALERROR;
		mono_destroy_compile (ctx->cfg);
		ctx->cfg = NULL;
	}

	if (mono_trace_is_traced (G_LOG_LEVEL_DEBUG, MONO_TRACE_AOT)) {
		char *name = mono_method_full_name (ctx->method, TRUE);
		mono_trace (G_LOG_LEVEL_DEBUG, MONO_TRACE_AOT, "clrjit: compiling %s%s", name, info->ILCode != ctx->code ? " with other IL" : "");
		g_free (name);
	}

	header = create_header (ctx, comp, info, error);
	if (!header) {
		mono_trace (G_LOG_LEVEL_WARNING, MONO_TRACE_AOT, "clrjit: %s: %s", ctx->method->name, mono_error_get_message (error));
		mono_error_cleanup (&ctx->error);
		mono_error_move (&ctx->error, error);
		return CORJIT_BADCODE;
	}

	*get_current_context () = NULL;
	ctx->generating = TRUE;
	cfg = mini_method_compile_with_header (ctx->method, ctx->opts, ctx->domain, JIT_FLAG_RUN_CCTORS, 0, -1, header);
	ctx->generating = FALSE;
	*get_current_context () = ctx;
	mono_metadata_free_mh (header);

	ctx->cfg = cfg;
	if (cfg->exception_type != MONO_EXCEPTION_NONE)
		return cfg->exception_type == MONO_EXCEPTION_INVALID_PROGRAM ? CORJIT_BADCODE : CORJIT_INTERNALERROR;

	*entry = cfg->native_code;
	*size = cfg->code_len;
	return CORJIT_OK;
}

static CORJIT_RESULT __stdcall
compile_original (void *comp, CORINFO_METHOD_INFO *info, unsigned int flags, BYTE **entry, ULONG *size)
{
	CORJIT_RESULT res;

	if (!mono_tls_get_jit_tls ())
		return CORJIT_INTERNALERROR;

	MONO_ENTER_GC_UNSAFE;
	res = compile_current_method (comp, info, entry, size);
	MONO_EXIT_GC_UNSAFE;
	return res;
}

void
mini_clrjit_init (void)
{
	gunichar2 path [MAX_PATH + 64];
	ClrJit * (__stdcall *get_jit) (void);
	ClrJitSetCompilerFunc set_compiler;
	HMODULE module;
	guint len;

	len = GetSystemWindowsDirectoryW (path, MAX_PATH);
	if (!len || len >= MAX_PATH)
		return;
	wcscpy (path + len, sizeof (gpointer) == 8 ? L"\\Microsoft.NET\\Framework64\\v4.0.30319\\clrjit.dll" :
		L"\\Microsoft.NET\\Framework\\v4.0.30319\\clrjit.dll");

	module = LoadLibraryExW (path, NULL, LOAD_WITH_ALTERED_SEARCH_PATH);
	if (!module)
		return;

	get_jit = (ClrJit * (__stdcall *) (void))GetProcAddress (module, "getJit");
	set_compiler = (ClrJitSetCompilerFunc)GetProcAddress (module, "RetiaroSetCompiler");
	if (!get_jit || !set_compiler) {
		FreeLibrary (module);
		return;
	}

	init_comp_table ();
	set_compiler (compile_original);
	jit = get_jit ();
	original_compile = jit->table [0];
	memcpy (original_code, original_compile, CODE_START_SIZE);
}

gboolean
mini_clrjit_is_replaced (void)
{
	return jit && (jit->table [0] != original_compile || memcmp (original_code, original_compile, CODE_START_SIZE));
}

static gboolean
is_framework_image (MonoImage *image)
{
	const char *root = mono_assembly_getrootdir ();
	size_t len = root ? strlen (root) : 0;

	if (image == mono_defaults.corlib)
		return TRUE;
	if (!len || !image->name)
		return FALSE;
	for (size_t i = 0; i < len; ++i) {
		const char a = image->name [i] == '/' ? '\\' : image->name [i];
		const char b = root [i] == '/' ? '\\' : root [i];
		if (g_ascii_tolower (a) != g_ascii_tolower (b))
			return FALSE;
	}
	return image->name [len] == '\\' || image->name [len] == '/';
}

static gboolean
has_application_struct (MonoGenericInst *inst)
{
	for (guint i = 0; inst && i < inst->type_argc; ++i) {
		MonoClass *klass = mono_class_from_mono_type_internal (inst->type_argv [i]);
		if (m_class_is_valuetype (klass) && !is_framework_image (m_class_get_image (klass)))
			return TRUE;
	}
	return FALSE;
}

/*
 * The methods of .NET Framework are compiled in advance. The JIT only gets their instances
 * over the structures of the application.
 */
static gboolean
is_precompiled (MonoMethod *method)
{
	if (method->dynamic || !is_framework_image (m_class_get_image (method->klass)))
		return FALSE;
	if (method->is_inflated) {
		MonoGenericContext *context = mono_method_get_context (method);
		return !has_application_struct (context->class_inst) && !has_application_struct (context->method_inst);
	}
	return TRUE;
}

/* The application has to see the methods, and their IL might not be valid yet */
gboolean
mini_clrjit_can_inline (MonoMethod *method)
{
	return !mini_clrjit_is_replaced () || method->wrapper_type != MONO_WRAPPER_NONE || is_precompiled (method);
}

static void
read_clauses (MethodBody *body, const guint8 *ptr, const guint8 *end)
{
	while (end - ptr >= 7) {
		ptr = (const guint8 *)(((gsize)ptr + 3) & ~(gsize)3);
		if (end - ptr < 4)
			return;

		const guint8 flags = ptr [0];
		const gboolean fat = (flags & METHOD_HEADER_SECTION_FAT_FORMAT) != 0;
		const guint32 size = fat ? ptr [1] | (ptr [2] << 8) | (ptr [3] << 16) : ptr [1];

		if (flags & METHOD_HEADER_SECTION_EHTABLE) {
			const guint32 count = size / (fat ? 24 : 12);
			if (count * (gsize)(fat ? 24 : 12) > end - ptr - 4)
				return;
			body->clauses = ptr + 4;
			body->fat_clauses = fat;
			body->num_clauses = count;
		}
		if (!(flags & METHOD_HEADER_SECTION_MORE_SECTS) || size < 4 || size > end - ptr)
			return;
		ptr += size;
	}
}

/* Unlike mono_method_get_header_checked (), this only looks at what .NET Framework looks at before it calls the JIT */
static gboolean
read_body (MiniClrJitContext *ctx, CORINFO_METHOD_INFO *info, MonoError *error)
{
	MonoImage *image = m_class_get_image (ctx->definition->klass);
	const char *end = image->raw_data + image->raw_data_len;
	guint32 rva, token;
	const char *ptr;

	rva = mono_metadata_decode_row_col (&image->tables [MONO_TABLE_METHOD], mono_metadata_token_index (ctx->definition->token) - 1, MONO_METHOD_RVA);
	ptr = rva ? mono_image_rva_map (image, rva) : NULL;
	if (!ptr || ptr < image->raw_data || ptr >= end)
		goto invalid;

	if ((*ptr & METHOD_HEADER_FORMAT_MASK) == METHOD_HEADER_TINY_FORMAT) {
		info->ILCode = (const BYTE *)ptr + 1;
		info->ILCodeSize = *(const guint8 *)ptr >> 2;
		info->maxStack = 8;
		if (info->ILCodeSize > end - ptr - 1)
			goto invalid;
		return TRUE;
	}

	if ((*ptr & METHOD_HEADER_FORMAT_MASK) != METHOD_HEADER_FAT_FORMAT || end - ptr < 12)
		goto invalid;
	info->ILCode = (const BYTE *)ptr + 12;
	info->ILCodeSize = read32 (ptr + 4);
	info->maxStack = read16 (ptr + 2);
	if (info->ILCodeSize > end - ptr - 12)
		goto invalid;
	if (*ptr & METHOD_HEADER_INIT_LOCALS)
		info->options |= CORINFO_OPT_INIT_LOCALS;
	if (*ptr & METHOD_HEADER_MORE_SECTS)
		read_clauses (&ctx->body, info->ILCode + info->ILCodeSize, (const guint8 *)end);
	info->EHcount = ctx->body.num_clauses;

	token = read32 (ptr + 8);
	if (token) {
		const int index = mono_metadata_token_index (token);
		if (!index || mono_metadata_table_bounds_check (image, MONO_TABLE_STANDALONESIG, index))
			goto invalid;
		ptr = mono_metadata_blob_heap (image, mono_metadata_decode_row_col (&image->tables [MONO_TABLE_STANDALONESIG], index - 1, MONO_STAND_ALONE_SIGNATURE));
		info->locals.cbSig = mono_metadata_decode_blob_size (ptr, &ptr);
		info->locals.pSig = (const BYTE *)ptr;
		if (info->locals.cbSig < 2 || *ptr != 0x07)
			goto invalid;
		info->locals.numArgs = mono_metadata_decode_value (ptr + 1, &ptr);
		info->locals.args = (const BYTE *)ptr;
	}
	return TRUE;

invalid:
	mono_error_set_bad_image (error, image, "The body of the method is not valid");
	return FALSE;
}

static void
append_type (GByteArray *sig, MonoType *type)
{
	const guint8 byref = MONO_TYPE_BYREF, internal = MONO_TYPE_INTERNAL;
	guint8 kind = type->type;

	if (type->byref)
		g_byte_array_append (sig, &byref, 1);
	if (kind <= MONO_TYPE_STRING || kind == MONO_TYPE_I || kind == MONO_TYPE_U || kind == MONO_TYPE_OBJECT) {
		g_byte_array_append (sig, &kind, 1);
	} else {
		MonoClass *klass = mono_class_from_mono_type_internal (type);
		g_byte_array_append (sig, &internal, 1);
		g_byte_array_append (sig, (const guint8 *)&klass, sizeof (klass));
	}
}

static GByteArray*
create_signature (guint8 kind, guint32 count, MonoType *ret, MonoType **types, guint32 *start)
{
	GByteArray *sig = g_byte_array_new ();
	char buf [8], *end;

	g_byte_array_append (sig, &kind, 1);
	mono_metadata_encode_value (count, buf, &end);
	g_byte_array_append (sig, (const guint8 *)buf, end - buf);
	if (ret)
		append_type (sig, ret);
	*start = sig->len;
	for (guint32 i = 0; i < count; ++i)
		append_type (sig, types [i]);
	return sig;
}

/* Dynamic methods, and those of System.Reflection.Emit */
static gboolean
read_dynamic_body (MiniClrJitContext *ctx, CORINFO_METHOD_INFO *info, MonoError *error)
{
	MonoMethodHeader *header = mono_method_get_header_checked (ctx->definition, error);
	guint32 start;

	if (!header)
		return FALSE;

	ctx->header = header;
	ctx->body.num_clauses = header->num_clauses;
	info->ILCode = header->code;
	info->ILCodeSize = header->code_size;
	info->maxStack = header->max_stack;
	info->EHcount = header->num_clauses;
	if (header->init_locals)
		info->options |= CORINFO_OPT_INIT_LOCALS;
	if (header->num_locals) {
		ctx->locals = create_signature (0x07, header->num_locals, NULL, header->locals, &start);
		info->locals.pSig = ctx->locals->data;
		info->locals.cbSig = ctx->locals->len;
		info->locals.args = ctx->locals->data + start;
		info->locals.numArgs = header->num_locals;
	}
	return TRUE;
}

static guint8
get_cor_type (MonoType *type)
{
	if (type->byref)
		return CORINFO_TYPE_BYREF;

	type = mono_type_get_underlying_type (type);
	switch (type->type) {
	case MONO_TYPE_VOID: return CORINFO_TYPE_VOID;
	case MONO_TYPE_BOOLEAN: return CORINFO_TYPE_BOOL;
	case MONO_TYPE_CHAR: return CORINFO_TYPE_CHAR;
	case MONO_TYPE_I1: return CORINFO_TYPE_BYTE;
	case MONO_TYPE_U1: return CORINFO_TYPE_UBYTE;
	case MONO_TYPE_I2: return CORINFO_TYPE_SHORT;
	case MONO_TYPE_U2: return CORINFO_TYPE_USHORT;
	case MONO_TYPE_I4: return CORINFO_TYPE_INT;
	case MONO_TYPE_U4: return CORINFO_TYPE_UINT;
	case MONO_TYPE_I8: return CORINFO_TYPE_LONG;
	case MONO_TYPE_U8: return CORINFO_TYPE_ULONG;
	case MONO_TYPE_I: return CORINFO_TYPE_NATIVEINT;
	case MONO_TYPE_U: return CORINFO_TYPE_NATIVEUINT;
	case MONO_TYPE_R4: return CORINFO_TYPE_FLOAT;
	case MONO_TYPE_R8: return CORINFO_TYPE_DOUBLE;
	case MONO_TYPE_PTR:
	case MONO_TYPE_FNPTR: return CORINFO_TYPE_PTR;
	case MONO_TYPE_TYPEDBYREF: return CORINFO_TYPE_REFANY;
	case MONO_TYPE_VALUETYPE: return CORINFO_TYPE_VALUECLASS;
	case MONO_TYPE_GENERICINST:
		return mono_type_generic_inst_is_valuetype (type) ? CORINFO_TYPE_VALUECLASS : CORINFO_TYPE_CLASS;
	default: return CORINFO_TYPE_CLASS;
	}
}

static void**
get_classes (MonoGenericInst *inst, guint32 *count)
{
	void **res;

	if (!inst)
		return NULL;
	*count = inst->type_argc;
	res = g_new (void *, inst->type_argc);
	for (guint i = 0; i < inst->type_argc; ++i)
		res [i] = mono_class_from_mono_type_internal (inst->type_argv [i]);
	return res;
}

static gboolean
read_signatures (MiniClrJitContext *ctx, CORINFO_METHOD_INFO *info, MonoError *error)
{
	MonoImage *image = m_class_get_image (ctx->definition->klass);
	MonoMethodSignature *sig = mono_method_signature_checked (ctx->method, error);
	CORINFO_SIG_INFO *args = &info->args;

	if (!sig)
		return FALSE;

	args->callConv = sig->call_convention;
	if (sig->hasthis)
		args->callConv |= CORINFO_CALLCONV_HASTHIS;
	if (sig->explicit_this)
		args->callConv |= CORINFO_CALLCONV_EXPLICITTHIS;
	if (sig->generic_param_count)
		args->callConv |= CORINFO_CALLCONV_GENERIC;
	args->numArgs = sig->param_count;
	args->retType = get_cor_type (sig->ret);
	if (args->retType == CORINFO_TYPE_VALUECLASS || args->retType == CORINFO_TYPE_CLASS)
		args->retTypeClass = mono_class_from_mono_type_internal (sig->ret);
	if (args->retTypeClass || (!sig->ret->byref && sig->ret->type == MONO_TYPE_VALUETYPE))
		args->retTypeSigClass = mono_class_from_mono_type_internal (sig->ret);

	if (ctx->header) {
		guint32 start;
		ctx->args = create_signature (args->callConv, sig->param_count, sig->ret, sig->params, &start);
		args->pSig = ctx->args->data;
		args->cbSig = ctx->args->len;
		args->args = ctx->args->data + start;
	} else {
		const char *ptr = mono_metadata_blob_heap (image, mono_metadata_decode_row_col (&image->tables [MONO_TABLE_METHOD],
			mono_metadata_token_index (ctx->definition->token) - 1, MONO_METHOD_SIGNATURE));
		args->cbSig = mono_metadata_decode_blob_size (ptr, &ptr);
		args->pSig = (const BYTE *)ptr;
		if (*ptr++ & CORINFO_CALLCONV_GENERIC)
			mono_metadata_decode_value (ptr, &ptr);
		mono_metadata_decode_value (ptr, &ptr);
		MonoGenericContainer *container = mono_method_get_generic_container (ctx->definition);
		if (!container)
			container = mono_class_try_get_generic_container (ctx->definition->klass);
		MonoType *ret = mono_metadata_parse_type_checked (image, container, 0, TRUE, ptr, &ptr, error);
		if (!ret)
			return FALSE;
		mono_metadata_free_type (ret);
		args->args = (const BYTE *)ptr;
	}

	if (ctx->method->is_inflated) {
		MonoGenericContext *context = mono_method_get_context (ctx->method);
		ctx->class_inst = get_classes (context->class_inst, &args->sigInst.classInstCount);
		ctx->method_inst = get_classes (context->method_inst, &args->sigInst.methInstCount);
		args->sigInst.classInst = ctx->class_inst;
		args->sigInst.methInst = ctx->method_inst;
	}

	info->locals.retType = CORINFO_TYPE_VOID;
	info->locals.flags = CORINFO_SIGFLAG_IS_LOCAL_SIG;
	info->locals.sigInst = args->sigInst;
	info->locals.scope = args->scope = info->scope;
	return TRUE;
}

/* Whether the replacement itself needs METHOD */
static gboolean
is_given_to_replacement (MonoMethod *method)
{
	for (MiniClrJitContext *ctx = mono_tls_get_jit_tls ()->clrjit_stack; ctx; ctx = ctx->previous) {
		if (ctx->method == method && !ctx->generating)
			return TRUE;
	}
	return FALSE;
}

/* Whether an exception that comes to a native frame with LMF leaves the replacement of the compiler */
gboolean
mini_clrjit_catches_exception (MonoLMF *lmf)
{
	MiniClrJitContext *ctx = mono_tls_get_jit_tls ()->clrjit_context;
	return ctx && ctx->lmf == lmf;
}

static void
leave_replacement (void)
{
	__builtin_longjmp (mono_tls_get_jit_tls ()->clrjit_context->catch_buffer, 1);
}

/* Make the thread continue in call_replacement () when it takes MCTX */
void
mini_clrjit_catch_exception (MonoObject *exception, MonoContext *mctx)
{
	/* Like after a call, with the room for the registers of the arguments on amd64 */
	const gsize sp = ((gsize)MONO_CONTEXT_GET_SP (mctx) & ~(gsize)15) - 32 - sizeof (gpointer);

	mono_tls_get_jit_tls ()->clrjit_context->exception = exception;
	MONO_CONTEXT_SET_SP (mctx, sp);
	MONO_CONTEXT_SET_IP (mctx, leave_replacement);
}

static MONO_NEVER_INLINE CORJIT_RESULT
call_replacement (MiniClrJitContext *ctx, CORINFO_METHOD_INFO *info)
{
	ClrJitCompileMethodFunc compile = (ClrJitCompileMethodFunc)jit->table [0];
	CORJIT_RESULT res;
	ULONG size = 0;

	ctx->lmf = mono_get_lmf ();
	if (__builtin_setjmp (ctx->catch_buffer))
		return CORJIT_INTERNALERROR;

	MONO_ENTER_GC_SAFE;
	res = compile (jit, ctx, info, CORJIT_FLAG_CALL_GETJITFLAGS, &ctx->entry, &size);
	MONO_EXIT_GC_SAFE;
	return res;
}

/*
 * mini_clrjit_compile_method:
 *
 *   Compile METHOD with the function which the application has put in the table of the JIT.
 *
 * Returns: the same as mini_method_compile (), or NULL when that function refuses the method, with ERROR set.
 */
MonoCompile*
mini_clrjit_compile_method (MonoMethod *method, guint32 opts, MonoDomain *domain, MonoError *error)
{
	MonoJitTlsData *jit_tls = mono_tls_get_jit_tls ();
	MonoDomain *current_domain = mono_domain_get ();
	MiniClrJitContext ctx, *current;
	CORINFO_METHOD_INFO info;
	CORJIT_RESULT res;
	gboolean valid;

	if ((method->wrapper_type != MONO_WRAPPER_NONE && method->wrapper_type != MONO_WRAPPER_DYNAMIC_METHOD) ||
			is_precompiled (method) || is_given_to_replacement (method))
		return mini_method_compile (method, opts, domain, JIT_FLAG_RUN_CCTORS, 0, -1);

	memset (&ctx, 0, sizeof (ctx));
	memset (&info, 0, sizeof (info));
	error_init (&ctx.error);
	ctx.table = comp_table;
	ctx.method = method;
	ctx.definition = get_definition (method);
	ctx.opts = opts;
	ctx.domain = domain;

	info.ftn = method;
	info.scope = m_class_get_image (method->dynamic ? method->klass : ctx.definition->klass);
	if (method->dynamic)
		info.scope = (void *)((gsize)method | 1);
	info.regionKind = CORINFO_REGION_JIT;

	if (ctx.definition->wrapper_type != MONO_WRAPPER_NONE || ctx.definition->sre_method)
		valid = read_dynamic_body (&ctx, &info, error);
	else
		valid = read_body (&ctx, &info, error);
	valid = valid && read_signatures (&ctx, &info, error);
	ctx.code = info.ILCode;

	if (valid) {
		current = jit_tls->clrjit_context;
		ctx.previous = jit_tls->clrjit_stack;
		jit_tls->clrjit_stack = &ctx;
		jit_tls->clrjit_context = &ctx;

		res = call_replacement (&ctx, &info);

		jit_tls->clrjit_context = current;
		jit_tls->clrjit_stack = ctx.previous;

		if (ctx.exception && mono_domain_get () != current_domain)
			mono_domain_set_fast (current_domain, TRUE);
		if (ctx.cfg && (ctx.exception || (ctx.cfg->exception_type == MONO_EXCEPTION_NONE && (res != CORJIT_OK || ctx.entry != ctx.cfg->native_code)))) {
			mono_destroy_compile (ctx.cfg);
			ctx.cfg = NULL;
		}
		if (ctx.exception) {
			mono_error_set_exception_instance (error, (MonoException *)ctx.exception);
		} else if (!ctx.cfg && !is_ok (&ctx.error)) {
			mono_error_move (error, &ctx.error);
		} else if (!ctx.cfg) {
			switch (res) {
			case CORJIT_OK:
				mono_error_set_not_supported (error, "The native code that a replacement of the JIT compiler made for %s is not supported.", method->name);
				break;
			case CORJIT_OUTOFMEM:
				mono_error_set_out_of_memory (error, "Insufficient memory to continue the execution of the program.");
				break;
			case CORJIT_INTERNALERROR:
				mono_error_set_generic_error (error, "System", "InvalidProgramException", sizeof (gpointer) == 8 ?
					"Common Language Runtime detected an invalid program." : "JIT Compiler encountered an internal limitation.");
				break;
			default:
				mono_error_set_generic_error (error, "System", "InvalidProgramException", "Common Language Runtime detected an invalid program.");
				break;
			}
		}
	}

	mono_error_cleanup (&ctx.error);
	if (ctx.header)
		mono_metadata_free_mh (ctx.header);
	if (ctx.locals)
		g_byte_array_free (ctx.locals, TRUE);
	if (ctx.args)
		g_byte_array_free (ctx.args, TRUE);
	g_free (ctx.class_inst);
	g_free (ctx.method_inst);
	return ctx.cfg;
}

#else

MONO_EMPTY_SOURCE_FILE (mini_clrjit);

#endif
