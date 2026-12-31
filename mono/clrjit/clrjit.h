/*
 * The interface between a .NET Framework runtime and its JIT compiler, in C.
 *
 * The names, the values and the layouts come from corinfo.h, corjit.h and corjitflags.h of
 * https://github.com/dotnet/coreclr/tree/922429db0144dd6f3b4324805464dae82857512a (v3.0.0).
 * .NET Framework 4.8.1 gives the same version identifier, and its tables were compared with them:
 * only getMethodNameFromMetadata () is different, it has one argument less.
 *
 * The MIT License (MIT)
 *
 * Copyright (c) .NET Foundation and Contributors
 *
 * All rights reserved.
 *
 * Permission is hereby granted, free of charge, to any person obtaining a copy
 * of this software and associated documentation files (the "Software"), to deal
 * in the Software without restriction, including without limitation the rights
 * to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
 * copies of the Software, and to permit persons to whom the Software is
 * furnished to do so, subject to the following conditions:
 *
 * The above copyright notice and this permission notice shall be included in all
 * copies or substantial portions of the Software.
 *
 * THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
 * IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
 * FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
 * AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
 * LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
 * OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
 * SOFTWARE.
 */

#ifndef __MONO_CLRJIT_H__
#define __MONO_CLRJIT_H__

#include <windows.h>

/* The C++ methods without a calling convention */
#ifdef __i386__
#define CLRJIT_THISCALL __attribute__((thiscall))
#else
#define CLRJIT_THISCALL
#endif

#define CLRJIT_VERSION_IDENTIFIER { 0xd609bed1, 0x7831, 0x49fc, { 0xbd, 0x49, 0xb6, 0xf0, 0x54, 0xdd, 0x4d, 0x46 } }

/* CorJitResult */
typedef int CORJIT_RESULT;
#define CORJIT_OK            0
#define CORJIT_BADCODE       ((int)0x80000001)
#define CORJIT_OUTOFMEM      ((int)0x80000002)
#define CORJIT_INTERNALERROR ((int)0x80000003)

/* CorJitFlag: the JIT calls getJitFlags () */
#define CORJIT_FLAG_CALL_GETJITFLAGS 0xffffffffu
#define CORJIT_FLAG_DEBUG_INFO        4
#define CORJIT_FLAG_SKIP_VERIFICATION 23
#define CORJIT_FLAG_FRAMED            31
#define CORJIT_FLAG_DESKTOP_QUIRKS    38

/* CorInfoCallConv: the first byte of a signature, and this */
#define CORINFO_CALLCONV_EXPLICITTHIS 0x40
#define CORINFO_CALLCONV_HASTHIS      0x20
#define CORINFO_CALLCONV_GENERIC      0x10
#define CORINFO_CALLCONV_PARAMTYPE    0x80

#define CORINFO_SIGFLAG_IS_LOCAL_SIG  0x01

/* CorInfoOptions */
#define CORINFO_OPT_INIT_LOCALS                    0x10
#define CORINFO_GENERICS_CTXT_FROM_THIS            0x20
#define CORINFO_GENERICS_CTXT_FROM_METHODDESC      0x40
#define CORINFO_GENERICS_CTXT_FROM_METHODTABLE     0x80

/* CorInfoRegionKind */
#define CORINFO_REGION_JIT 3

/* CorInfoType */
enum {
	CORINFO_TYPE_UNDEF, CORINFO_TYPE_VOID, CORINFO_TYPE_BOOL, CORINFO_TYPE_CHAR, CORINFO_TYPE_BYTE, CORINFO_TYPE_UBYTE,
	CORINFO_TYPE_SHORT, CORINFO_TYPE_USHORT, CORINFO_TYPE_INT, CORINFO_TYPE_UINT, CORINFO_TYPE_LONG, CORINFO_TYPE_ULONG,
	CORINFO_TYPE_NATIVEINT, CORINFO_TYPE_NATIVEUINT, CORINFO_TYPE_FLOAT, CORINFO_TYPE_DOUBLE, CORINFO_TYPE_STRING,
	CORINFO_TYPE_PTR, CORINFO_TYPE_BYREF, CORINFO_TYPE_VALUECLASS, CORINFO_TYPE_CLASS, CORINFO_TYPE_REFANY, CORINFO_TYPE_VAR
};
#define CORINFO_TYPE_MOD_PINNED 0x40

/* CorInfoFlag */
#define CORINFO_FLG_PROTECTED      0x00000004
#define CORINFO_FLG_STATIC         0x00000008
#define CORINFO_FLG_FINAL          0x00000010
#define CORINFO_FLG_SYNCH          0x00000020
#define CORINFO_FLG_VIRTUAL        0x00000040
#define CORINFO_FLG_ABSTRACT       0x00000400
#define CORINFO_FLG_FORCEINLINE    0x00010000
#define CORINFO_FLG_SHAREDINST     0x00020000
#define CORINFO_FLG_PINVOKE        0x00080000
#define CORINFO_FLG_CONSTRUCTOR    0x00800000
#define CORINFO_FLG_NOSECURITYWRAP 0x04000000
#define CORINFO_FLG_DONT_INLINE    0x10000000

typedef struct {
	unsigned int classInstCount;
	void       **classInst;
	unsigned int methInstCount;
	void       **methInst;
} CORINFO_SIG_INST;

typedef struct {
	unsigned int     callConv;
	void            *retTypeClass;
	void            *retTypeSigClass;
	unsigned int     retType : 8;
	unsigned int     flags   : 8;
	unsigned int     numArgs : 16;
	CORINFO_SIG_INST sigInst;
	const BYTE      *args;
	const BYTE      *pSig;
	unsigned int     cbSig;
	void            *scope;
	unsigned int     token;
} CORINFO_SIG_INFO;

typedef struct {
	void            *ftn;
	void            *scope;
	const BYTE      *ILCode;
	unsigned int     ILCodeSize;
	unsigned int     maxStack;
	unsigned int     EHcount;
	unsigned int     options;
	unsigned int     regionKind;
	CORINFO_SIG_INFO args;
	CORINFO_SIG_INFO locals;
} CORINFO_METHOD_INFO;

typedef struct {
	unsigned int Flags;
	unsigned int TryOffset;
	unsigned int TryLength;
	unsigned int HandlerOffset;
	unsigned int HandlerLength;
	unsigned int ClassToken; /* or FilterOffset */
} CORINFO_EH_CLAUSE;

/*
 * The methods of ICorJitInfo, which the runtime gives to compileMethod (), in the order of its table.
 * The number is the space which the arguments use on the stack on x86, in words.
 */
#define CLRJIT_ICORJITINFO \
	SLOT (getMethodAttribs, 1) \
	SLOT (setMethodAttribs, 2) \
	SLOT (getMethodSig, 3) \
	SLOT (getMethodInfo, 2) \
	SLOT (canInline, 3) \
	SLOT (reportInliningDecision, 4) \
	SLOT (canTailCall, 4) \
	SLOT (reportTailCallDecision, 5) \
	SLOT (getEHinfo, 3) \
	SLOT (getMethodClass, 1) \
	SLOT (getMethodModule, 1) \
	SLOT (getMethodVTableOffset, 4) \
	SLOT (resolveVirtualMethod, 3) \
	SLOT (getUnboxedEntry, 2) \
	SLOT (getDefaultEqualityComparerClass, 1) \
	SLOT (expandRawHandleIntrinsic, 2) \
	SLOT (getIntrinsicID, 2) \
	SLOT (isInSIMDModule, 1) \
	SLOT (getUnmanagedCallConv, 1) \
	SLOT (pInvokeMarshalingRequired, 2) \
	SLOT (satisfiesMethodConstraints, 2) \
	SLOT (isCompatibleDelegate, 5) \
	SLOT (isInstantiationOfVerifiedGeneric, 1) \
	SLOT (initConstraintsForVerification, 3) \
	SLOT (canSkipMethodVerification, 1) \
	SLOT (methodMustBeLoadedBeforeCodeIsRun, 1) \
	SLOT (mapMethodDeclToMethodImpl, 1) \
	SLOT (getGSCookie, 2) \
	SLOT (resolveToken, 1) \
	SLOT (tryResolveToken, 1) \
	SLOT (findSig, 4) \
	SLOT (findCallSiteSig, 4) \
	SLOT (getTokenTypeAsHandle, 1) \
	SLOT (canSkipVerification, 1) \
	SLOT (isValidToken, 2) \
	SLOT (isValidStringRef, 2) \
	SLOT (shouldEnforceCallvirtRestriction, 1) \
	SLOT (asCorInfoType, 1) \
	SLOT (getClassName, 1) \
	SLOT (getClassNameFromMetadata, 2) \
	SLOT (getTypeInstantiationArgument, 2) \
	SLOT (appendClassName, 6) \
	SLOT (isValueClass, 1) \
	SLOT (canInlineTypeCheck, 2) \
	SLOT (canInlineTypeCheckWithObjectVTable, 1) \
	SLOT (getClassAttribs, 1) \
	SLOT (isStructRequiringStackAllocRetBuf, 1) \
	SLOT (getClassModule, 1) \
	SLOT (getModuleAssembly, 1) \
	SLOT (getAssemblyName, 1) \
	SLOT (LongLifetimeMalloc, 1) \
	SLOT (LongLifetimeFree, 1) \
	SLOT (getClassModuleIdForStatics, 3) \
	SLOT (getClassSize, 1) \
	SLOT (getHeapClassSize, 1) \
	SLOT (canAllocateOnStack, 1) \
	SLOT (getClassAlignmentRequirement, 2) \
	SLOT (getClassGClayout, 2) \
	SLOT (getClassNumInstanceFields, 1) \
	SLOT (getFieldInClass, 2) \
	SLOT (checkMethodModifier, 3) \
	SLOT (getNewHelper, 3) \
	SLOT (getNewArrHelper, 1) \
	SLOT (getCastingHelper, 2) \
	SLOT (getSharedCCtorHelper, 1) \
	SLOT (getSecurityPrologHelper, 1) \
	SLOT (getTypeForBox, 1) \
	SLOT (getBoxHelper, 1) \
	SLOT (getUnBoxHelper, 1) \
	SLOT (getReadyToRunHelper, 4) \
	SLOT (getReadyToRunDelegateCtorHelper, 3) \
	SLOT (getHelperName, 1) \
	SLOT (initClass, 4) \
	SLOT (classMustBeLoadedBeforeCodeIsRun, 1) \
	SLOT (getBuiltinClass, 1) \
	SLOT (getTypeForPrimitiveValueClass, 1) \
	SLOT (getTypeForPrimitiveNumericClass, 1) \
	SLOT (canCast, 2) \
	SLOT (areTypesEquivalent, 2) \
	SLOT (compareTypesForCast, 2) \
	SLOT (compareTypesForEquality, 2) \
	SLOT (mergeClasses, 2) \
	SLOT (isMoreSpecificType, 2) \
	SLOT (getParentType, 1) \
	SLOT (getChildType, 2) \
	SLOT (satisfiesClassConstraints, 1) \
	SLOT (isSDArray, 1) \
	SLOT (getArrayRank, 1) \
	SLOT (getArrayInitializationData, 2) \
	SLOT (canAccessClass, 3) \
	SLOT (getFieldName, 2) \
	SLOT (getFieldClass, 1) \
	SLOT (getFieldType, 3) \
	SLOT (getFieldOffset, 1) \
	SLOT (isWriteBarrierHelperRequired, 1) \
	SLOT (getFieldInfo, 4) \
	SLOT (isFieldStatic, 1) \
	SLOT (getBoundaries, 4) \
	SLOT (setBoundaries, 3) \
	SLOT (getVars, 4) \
	SLOT (setVars, 3) \
	SLOT (allocateArray, 1) \
	SLOT (freeArray, 1) \
	SLOT (getArgNext, 1) \
	SLOT (getArgType, 3) \
	SLOT (getArgClass, 2) \
	SLOT (getHFAType, 1) \
	SLOT (GetErrorHRESULT, 1) \
	SLOT (GetErrorMessage, 2) \
	SLOT (FilterException, 1) \
	SLOT (HandleException, 1) \
	SLOT (ThrowExceptionForJitResult, 1) \
	SLOT (ThrowExceptionForHelper, 1) \
	SLOT (runWithErrorTrap, 2) \
	SLOT (getEEInfo, 1) \
	SLOT (getJitTimeLogFilename, 0) \
	SLOT (getMethodDefFromMethod, 1) \
	SLOT (getMethodName, 2) \
	SLOT (getMethodNameFromMetadata, 3) \
	SLOT (getMethodHash, 1) \
	SLOT (findNameOfToken, 4) \
	SLOT (getSystemVAmd64PassStructInRegisterDescriptor, 2) \
	SLOT (getThreadTLSIndex, 1) \
	SLOT (getInlinedCallFrameVptr, 1) \
	SLOT (getAddrOfCaptureThreadGlobal, 1) \
	SLOT (getHelperFtn, 2) \
	SLOT (getFunctionEntryPoint, 3) \
	SLOT (getFunctionFixedEntryPoint, 2) \
	SLOT (getMethodSync, 2) \
	SLOT (getLazyStringLiteralHelper, 1) \
	SLOT (embedModuleHandle, 2) \
	SLOT (embedClassHandle, 2) \
	SLOT (embedMethodHandle, 2) \
	SLOT (embedFieldHandle, 2) \
	SLOT (embedGenericHandle, 3) \
	SLOT (getLocationOfThisType, 2) \
	SLOT (getPInvokeUnmanagedTarget, 2) \
	SLOT (getAddressOfPInvokeFixup, 2) \
	SLOT (getAddressOfPInvokeTarget, 2) \
	SLOT (GetCookieForPInvokeCalliSig, 2) \
	SLOT (canGetCookieForPInvokeCalliSig, 1) \
	SLOT (getJustMyCodeHandle, 2) \
	SLOT (GetProfilingHandle, 3) \
	SLOT (getCallInfo, 5) \
	SLOT (canAccessFamily, 2) \
	SLOT (isRIDClassDomainID, 1) \
	SLOT (getClassDomainID, 2) \
	SLOT (getFieldAddress, 2) \
	SLOT (getStaticFieldCurrentClass, 2) \
	SLOT (getVarArgsHandle, 2) \
	SLOT (canGetVarArgsHandle, 1) \
	SLOT (constructStringLiteral, 3) \
	SLOT (emptyStringLiteral, 1) \
	SLOT (getFieldThreadLocalStoreID, 2) \
	SLOT (setOverride, 2) \
	SLOT (addActiveDependency, 2) \
	SLOT (GetDelegateCtor, 4) \
	SLOT (MethodCompileComplete, 1) \
	SLOT (getTailCallCopyArgsThunk, 2) \
	SLOT (convertPInvokeCalliToCall, 2) \
	SLOT (getMemoryManager, 0) \
	SLOT (allocMem, 8) \
	SLOT (reserveUnwindInfo, 3) \
	SLOT (allocUnwindInfo, 7) \
	SLOT (allocGCInfo, 1) \
	SLOT (yieldExecution, 0) \
	SLOT (setEHcount, 1) \
	SLOT (setEHinfo, 2) \
	SLOT (logMsg, 3) \
	SLOT (doAssert, 3) \
	SLOT (reportFatalError, 1) \
	SLOT (allocMethodBlockCounts, 2) \
	SLOT (getMethodBlockCounts, 4) \
	SLOT (recordCallSite, 3) \
	SLOT (recordRelocation, 5) \
	SLOT (getRelocTypeHint, 1) \
	SLOT (getModuleNativeEntryPointRange, 2) \
	SLOT (getExpectedTargetArchitecture, 0) \
	SLOT (getJitFlags, 2)

/* What applications get from getJit () */
typedef struct {
	const void * const *table;
} ClrJit;

typedef CORJIT_RESULT (__stdcall *ClrJitCompileFunc) (void *comp, CORINFO_METHOD_INFO *info, unsigned int flags, BYTE **entry, ULONG *size);
typedef void (__stdcall *ClrJitSetCompilerFunc) (ClrJitCompileFunc compiler);
typedef CORJIT_RESULT (__stdcall *ClrJitCompileMethodFunc) (ClrJit *self, void *comp, CORINFO_METHOD_INFO *info, unsigned int flags, BYTE **entry, ULONG *size);

#endif
