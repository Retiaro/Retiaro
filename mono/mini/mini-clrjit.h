/**
 * \file
 * Compile methods through clrjit.dll when an application has replaced its compileMethod ().
 */

#ifndef __MONO_MINI_CLRJIT_H__
#define __MONO_MINI_CLRJIT_H__

#include "mini.h"

#if defined (HOST_WIN32) && defined (__GNUC__) && (defined (TARGET_X86) || defined (TARGET_AMD64))

#define MONO_CLRJIT 1

void mini_clrjit_init (void);
gboolean mini_clrjit_is_replaced (void);
gboolean mini_clrjit_can_inline (MonoMethod *method);
MonoCompile* mini_clrjit_compile_method (MonoMethod *method, guint32 opts, MonoDomain *domain, MonoError *error);
gboolean mini_clrjit_catches_exception (MonoLMF *lmf);
void mini_clrjit_catch_exception (MonoObject *exception, MonoContext *mctx);

#else

#define mini_clrjit_init()
#define mini_clrjit_is_replaced() FALSE
#define mini_clrjit_can_inline(method) TRUE
#define mini_clrjit_compile_method(method, opts, domain, error) NULL
#define mini_clrjit_catches_exception(lmf) FALSE
#define mini_clrjit_catch_exception(exception, mctx)

#endif

#endif /* __MONO_MINI_CLRJIT_H__ */
