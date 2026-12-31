/*
 * clrjit.dll: the JIT compiler library of .NET Framework.
 *
 * The compiler itself is in the runtime. This gives the object that applications get from getJit (),
 * and the runtime calls compileMethod () through it when an application has replaced it.
 */

#include <windows.h>
#include "clrjit.h"

static CORJIT_RESULT __stdcall compile_method (ClrJit *self, void *comp, CORINFO_METHOD_INFO *info, unsigned int flags, BYTE **entry, ULONG *size);

static void CLRJIT_THISCALL
clear_cache (ClrJit *self)
{
}

static BOOL CLRJIT_THISCALL
is_cache_cleanup_required (ClrJit *self)
{
	return FALSE;
}

static void CLRJIT_THISCALL
process_shutdown_work (ClrJit *self, void *info)
{
}

static void CLRJIT_THISCALL
get_version_identifier (ClrJit *self, GUID *version)
{
	static const GUID id = CLRJIT_VERSION_IDENTIFIER;

	*version = id;
}

static unsigned int CLRJIT_THISCALL
get_max_intrinsic_simd_vector_length (ClrJit *self, UINT64 flags)
{
	return 0;
}

static void CLRJIT_THISCALL
set_real_jit (ClrJit *self, void *jit)
{
}

static const void * const table [] = {
	(const void *)compile_method,
	(const void *)clear_cache,
	(const void *)is_cache_cleanup_required,
	(const void *)process_shutdown_work,
	(const void *)get_version_identifier,
	(const void *)get_max_intrinsic_simd_vector_length,
	(const void *)set_real_jit
};

static ClrJit jit = { table };

static ClrJitCompileFunc runtime_compile;

static CORJIT_RESULT __stdcall
compile_method (ClrJit *self, void *comp, CORINFO_METHOD_INFO *info, unsigned int flags, BYTE **entry, ULONG *size)
{
	if (!runtime_compile)
		return CORJIT_INTERNALERROR;
	return runtime_compile (comp, info, flags, entry, size);
}

ClrJit * __stdcall
getJit (void)
{
	return &jit;
}

void __stdcall
jitStartup (void *host)
{
}

void __stdcall
sxsJitStartup (void *callbacks)
{
}

/* Not in .NET Framework */
void __stdcall
RetiaroSetCompiler (ClrJitCompileFunc compiler)
{
	runtime_compile = compiler;
}

BOOL WINAPI
DllMain (HINSTANCE instance, DWORD reason, LPVOID reserved)
{
	if (reason == DLL_PROCESS_ATTACH)
		DisableThreadLibraryCalls (instance);
	return TRUE;
}
