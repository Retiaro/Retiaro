/*
 * Fake COM objects for the tests of wminet_utils.dll. They write every call that
 * they receive to a log, with the values of the arguments.
 *
 * Licensed under the MIT license. See LICENSE file in the project root for full license information.
 */
#define COBJMACROS
#define CINTERFACE
#include <initguid.h>
#include <windows.h>
#include <objbase.h>
#include <oleauto.h>
#include <sddl.h>
#include <wbemidl.h>
#include <stdarg.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

DEFINE_GUID (IID_EventSource, 0x87a5ad68, 0xa38a, 0x43ef, 0xac, 0xa9, 0xef, 0xe9, 0x10, 0xe5, 0xd2, 0x4c);
DEFINE_GUID (IID_ManagedObject, 0xc3fcc19e, 0xa970, 0x11d2, 0x8b, 0x5a, 0x00, 0xa0, 0xc9, 0xb7, 0xc9, 0xc4);
DEFINE_GUID (IID_Agile, 0x94ea2b94, 0xe9cc, 0x49e0, 0xc0, 0xff, 0xee, 0x64, 0xca, 0x8f, 0x5b, 0x90);
DEFINE_GUID (IID_ProxyManager, 0x00000008, 0x0000, 0x0000, 0xc0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x46);

static int tests, failures, skipped;
static char context [128];

static void
ok_ (int line, int condition, const char *format, ...)
{
	va_list args;

	tests++;
	if (condition)
		return;
	failures++;
	printf ("line %d: failed: %s", line, context);
	va_start (args, format);
	vprintf (format, args);
	va_end (args);
	fflush (stdout);
}
#define ok(...) ok_ (__LINE__, __VA_ARGS__)
#define ok_hr(expression, expected) do { \
		HRESULT hr_ = (expression), expected_ = (expected); \
		ok (hr_ == expected_, "%s returned 0x%08lx, expected 0x%08lx\n", #expression, hr_, expected_); \
	} while (0)
#define skip(...) do { skipped++; printf ("line %d: skipped: ", __LINE__); printf (__VA_ARGS__); } while (0)

/*
 * The log
 */

static CRITICAL_SECTION log_lock;
static char log_text [8192];

static void
log_add (const char *format, ...)
{
	SIZE_T length;
	va_list args;

	EnterCriticalSection (&log_lock);
	length = strlen (log_text);
	if (length && length < sizeof (log_text) - 1)
		log_text [length++] = ' ';
	va_start (args, format);
	vsnprintf (log_text + length, sizeof (log_text) - length, format, args);
	va_end (args);
	log_text [sizeof (log_text) - 1] = 0;
	LeaveCriticalSection (&log_lock);
}

static void
log_check (int line, const char *expected)
{
	ok_ (line, !strcmp (log_text, expected), "\n     calls: %s\n  expected: %s\n", log_text, expected);
	log_text [0] = 0;
}
#define ok_log(expected) log_check (__LINE__, expected)

/*
 * The objects
 */

typedef struct Mock Mock;
typedef struct { const void *vtbl; Mock *mock; } Face;

struct Mock {
	Face iface;		/* the main interface */
	Face unknown;		/* IUnknown, at another address as for a proxy */
	Face security;		/* IClientSecurity */
	const char *name;
	const IID *iid;
	const IID *extra_iid;	/* another interface, at the address of unknown */
	LONG ref;
	HRESULT hr;		/* returned by the methods */
	int out_slot, out_arg;	/* which argument of which method receives out */
	Mock *out;
	Mock *out2;
	int out2_arg;		/* a second object, of the same method */
	/* IClientSecurity */
	BOOL has_security;
	DWORD service, authorization, level;
	HRESULT query_hr, set_hr, set_unknown_hr;
};

static const char *
pointer_name (const Mock *mock, const void *pointer)
{
	static __thread char buffers [16][24];
	static __thread int next;
	char *buffer = buffers [next++ % 16];

	if (pointer == &mock->iface)
		return "iface";
	if (pointer == &mock->unknown)
		return "unknown";
	snprintf (buffer, sizeof (buffers [0]), "%lx", (unsigned long) (ULONG_PTR) pointer);
	return buffer;
}

static const char *
iid_name (REFIID iid)
{
	static const struct { const IID *iid; const char *name; } known [] = {
		{ &IID_IUnknown, "IUnknown" }, { &IID_IClientSecurity, "IClientSecurity" }, { &IID_IWbemServices, "IWbemServices" },
		{ &IID_IEnumWbemClassObject, "IEnumWbemClassObject" }, { &IID_IWbemCallResult, "IWbemCallResult" },
		{ &IID_IErrorInfo, "IErrorInfo" }, { &IID_IMarshal, "IMarshal" }, { &IID_IMultiQI, "IMultiQI" },
		{ &IID_ProxyManager, "IProxyManager" }, { &IID_ManagedObject, "IManagedObject" }, { &IID_Agile, "IAgileObject" },
		{ &IID_IWbemObjectAccess, "IWbemObjectAccess" }, { &IID_IWbemClassObject, "IWbemClassObject" },
		{ &IID_EventSource, "IWmiEventSource" }, { &IID_IWbemObjectSink, "IWbemObjectSink" }, { &IID_IWbemLocator, "IWbemLocator" },
		{ &IID_IUnsecuredApartment, "IUnsecuredApartment" }, { &IID_IWbemUnsecuredApartment, "IWbemUnsecuredApartment" },
		{ &IID_IClassFactory, "IClassFactory" }, { &IID_ISupportErrorInfo, "ISupportErrorInfo" },
	};
	static __thread char text [40];
	int i;

	for (i = 0; i < (int) ARRAYSIZE (known); i++)
		if (IsEqualIID (iid, known [i].iid))
			return known [i].name;
	snprintf (text, sizeof (text), "%08lx-%04x-%04x", iid->Data1, iid->Data2, iid->Data3);
	return text;
}

static HRESULT STDMETHODCALLTYPE
mock_query_interface (Face *face, REFIID iid, void **object)
{
	Mock *mock = face->mock;

	log_add ("%s:QI(%s)", mock->name, iid_name (iid));
	*object = NULL;
	if (IsEqualIID (iid, &IID_IUnknown) || (mock->extra_iid && IsEqualIID (iid, mock->extra_iid)))
		*object = &mock->unknown;
	else if (IsEqualIID (iid, mock->iid))
		*object = &mock->iface;
	else if (mock->has_security && IsEqualIID (iid, &IID_IClientSecurity))
		*object = &mock->security;
	if (!*object)
		return E_NOINTERFACE;
	InterlockedIncrement (&mock->ref);
	return S_OK;
}

static ULONG STDMETHODCALLTYPE
mock_add_ref (Face *face)
{
	return InterlockedIncrement (&face->mock->ref);
}

static ULONG STDMETHODCALLTYPE
mock_release (Face *face)
{
	return InterlockedDecrement (&face->mock->ref);
}

/* Every method: write the slot and the arguments, give the object that the test wants */
static HRESULT
mock_call (Face *face, int slot, int count, const UINT_PTR *args)
{
	Mock *mock = face->mock;
	char text [256] = "";
	int i, length = 0;

	for (i = 0; i < count; i++)
		length += snprintf (text + length, sizeof (text) - length, "%s%s", i ? "," : "",
			slot == mock->out_slot && (i == mock->out_arg || (i && i == mock->out2_arg)) ? args [i] ? "out" : "0" : pointer_name (mock, (void *) args [i]));
	log_add ("%s:%d(%s)", mock->name, slot, text);
	if (slot == mock->out_slot && args [mock->out_arg]) {
		*(void **) args [mock->out_arg] = mock->out ? &mock->out->iface : NULL;
		if (mock->out)
			InterlockedIncrement (&mock->out->ref);
	}
	if (slot == mock->out_slot && mock->out2_arg && args [mock->out2_arg]) {
		*(void **) args [mock->out2_arg] = mock->out2 ? &mock->out2->iface : NULL;
		if (mock->out2)
			InterlockedIncrement (&mock->out2->ref);
	}
	return mock->hr;
}

#define T UINT_PTR
#define P0
#define P1 , T a
#define P2 P1, T b
#define P3 P2, T c
#define P4 P3, T d
#define P5 P4, T e
#define P6 P5, T f
#define P7 P6, T g
#define P8 P7, T h
#define A0 0
#define A1 a
#define A2 a, b
#define A3 a, b, c
#define A4 a, b, c, d
#define A5 a, b, c, d, e
#define A6 a, b, c, d, e, f
#define A7 a, b, c, d, e, f, g
#define A8 a, b, c, d, e, f, g, h
/* A LONG and a 64-bit value */
#ifdef _WIN64
#define QWORD_ARGS 2
#else
#define QWORD_ARGS 3
#endif
#define METHOD(class, slot, count) METHOD_ (class, slot, count)
#define METHOD_(class, slot, count) \
	static HRESULT STDMETHODCALLTYPE class ## _ ## slot (Face *face P ## count) \
	{ const T args [] = { A ## count }; return mock_call (face, slot, count, args); }
#define ENTRY(class, slot, count) , class ## _ ## slot
#define VTABLE(class) \
	class (METHOD) \
	static const void *const class ## _vtbl [] = { mock_query_interface, mock_add_ref, mock_release class (ENTRY) };

/* class (slot, number of arguments), from the interface definitions of the SDK */
#define SERVICES(X) X (SERVICES, 3, 5) X (SERVICES, 4, 1) X (SERVICES, 5, 2) X (SERVICES, 6, 5) X (SERVICES, 7, 4) \
	X (SERVICES, 8, 4) X (SERVICES, 9, 4) X (SERVICES, 10, 4) X (SERVICES, 11, 4) X (SERVICES, 12, 4) X (SERVICES, 13, 4) \
	X (SERVICES, 14, 4) X (SERVICES, 15, 4) X (SERVICES, 16, 4) X (SERVICES, 17, 4) X (SERVICES, 18, 4) X (SERVICES, 19, 4) \
	X (SERVICES, 20, 5) X (SERVICES, 21, 5) X (SERVICES, 22, 5) X (SERVICES, 23, 5) X (SERVICES, 24, 7) X (SERVICES, 25, 6)
#define ENUMERATOR(X) X (ENUMERATOR, 3, 0) X (ENUMERATOR, 4, 4) X (ENUMERATOR, 5, 2) X (ENUMERATOR, 6, 1) X (ENUMERATOR, 7, 2)
#define RESULT(X) X (RESULT, 3, 2) X (RESULT, 4, 2) X (RESULT, 5, 2) X (RESULT, 6, 2)
#define ERRORINFO(X) X (ERRORINFO, 3, 1) X (ERRORINFO, 4, 1) X (ERRORINFO, 5, 1) X (ERRORINFO, 6, 1) X (ERRORINFO, 7, 1)
#define OBJECT(X) X (OBJECT, 3, 1) X (OBJECT, 4, 5) X (OBJECT, 5, 4) X (OBJECT, 6, 1) X (OBJECT, 7, 4) X (OBJECT, 8, 1) \
	X (OBJECT, 9, 5) X (OBJECT, 10, 0) X (OBJECT, 11, 2) X (OBJECT, 12, 1) X (OBJECT, 13, 2) X (OBJECT, 14, 2) X (OBJECT, 15, 2) \
	X (OBJECT, 16, 2) X (OBJECT, 17, 2) X (OBJECT, 18, 1) X (OBJECT, 19, 4) X (OBJECT, 20, 4) X (OBJECT, 21, 1) X (OBJECT, 22, 1) \
	X (OBJECT, 23, 4) X (OBJECT, 24, 0) X (OBJECT, 25, 2) X (OBJECT, 26, 2) X (OBJECT, 27, 3) X (OBJECT, 28, 3) \
	X (OBJECT, 29, 4) X (OBJECT, 30, 2) X (OBJECT, 31, 2) X (OBJECT, 32, 2) X (OBJECT, 33, QWORD_ARGS) X (OBJECT, 34, 3) \
	X (OBJECT, 35, 1) X (OBJECT, 36, 1)
#define QUALIFIERS(X) X (QUALIFIERS, 3, 4) X (QUALIFIERS, 4, 3) X (QUALIFIERS, 5, 1) X (QUALIFIERS, 6, 2) X (QUALIFIERS, 7, 1) \
	X (QUALIFIERS, 8, 4) X (QUALIFIERS, 9, 0)
#define THREADING(X) X (THREADING, 3, 1) X (THREADING, 4, 1) X (THREADING, 5, 1) X (THREADING, 6, 1)
#define LOCATOR(X) X (LOCATOR, 3, 8)
#define MARSHAL(X) X (MARSHAL, 4, 6) X (MARSHAL, 5, 6) X (MARSHAL, 6, 3) X (MARSHAL, 7, 1) X (MARSHAL, 8, 1)
#define SINK(X) X (SINK, 3, 2) X (SINK, 4, 4)
#define SOURCE(X) X (SOURCE, 3, 1) X (SOURCE, 4, 4)
#define UNKNOWN(X)

VTABLE (SERVICES)
VTABLE (ENUMERATOR)
VTABLE (RESULT)
VTABLE (ERRORINFO)
VTABLE (OBJECT)
VTABLE (QUALIFIERS)
VTABLE (THREADING)
VTABLE (LOCATOR)
VTABLE (SOURCE)
VTABLE (UNKNOWN)
VTABLE (SINK)
MARSHAL (METHOD)

/* IClientSecurity */

static HRESULT STDMETHODCALLTYPE
security_query (Face *face, void *proxy, DWORD *service, DWORD *authorization, OLECHAR **principal, DWORD *level, DWORD *impersonation, void **auth, DWORD *capabilities)
{
	Mock *mock = face->mock;

	log_add ("%s:Query(%s)", mock->name, pointer_name (mock, proxy));
	if (principal)
		*principal = NULL;
	if (FAILED (mock->query_hr))
		return mock->query_hr;
	if (service)
		*service = mock->service;
	if (authorization)
		*authorization = mock->authorization;
	if (level)
		*level = mock->level;
	if (impersonation)
		*impersonation = RPC_C_IMP_LEVEL_IDENTIFY;
	if (auth)
		*auth = NULL;
	if (capabilities)
		*capabilities = EOAC_NONE;
	return mock->query_hr;
}

static HRESULT STDMETHODCALLTYPE
security_set (Face *face, void *proxy, DWORD service, DWORD authorization, OLECHAR *principal, DWORD level, DWORD impersonation, void *auth, DWORD capabilities)
{
	Mock *mock = face->mock;
	COAUTHIDENTITY *identity = auth;
	char auth_text [128] = "0", principal_text [64] = "0", user [40] = "0", domain [40] = "0", password [40] = "0";

	if (principal == COLE_DEFAULT_PRINCIPAL)
		strcpy (principal_text, "default");
	else if (principal)
		snprintf (principal_text, sizeof (principal_text), "'%ls'", principal);
	if (auth == COLE_DEFAULT_AUTHINFO) {
		strcpy (auth_text, "default");
	} else if (auth) {
		/* The lengths count, not the terminator */
		if (identity->User)
			snprintf (user, sizeof (user), "'%.*ls'", (int) identity->UserLength, (WCHAR *) identity->User);
		if (identity->Domain)
			snprintf (domain, sizeof (domain), "'%.*ls'", (int) identity->DomainLength, (WCHAR *) identity->Domain);
		if (identity->Password)
			snprintf (password, sizeof (password), "'%.*ls'", (int) identity->PasswordLength, (WCHAR *) identity->Password);
		snprintf (auth_text, sizeof (auth_text), "{%s,%s,%s,%lu}", user, domain, password, identity->Flags);
	}
	log_add ("%s:Set(%s,%ld,%ld,%s,%ld,%ld,%s,%lx)", mock->name, pointer_name (mock, proxy), (LONG) service, (LONG) authorization,
		principal_text, (LONG) level, (LONG) impersonation, auth_text, capabilities);
	return proxy == &mock->unknown ? mock->set_unknown_hr : mock->set_hr;
}

static HRESULT STDMETHODCALLTYPE
security_copy (Face *face, IUnknown *proxy, IUnknown **copy)
{
	log_add ("%s:Copy(%s)", face->mock->name, pointer_name (face->mock, proxy));
	*copy = NULL;
	return E_NOTIMPL;
}

static const void *const security_vtbl [] = { mock_query_interface, mock_add_ref, mock_release, security_query, security_set, security_copy };

static void
mock_init (Mock *mock, const char *name, const void *vtbl, const IID *iid)
{
	memset (mock, 0, sizeof (*mock));
	mock->iface.vtbl = vtbl;
	mock->unknown.vtbl = UNKNOWN_vtbl;
	mock->security.vtbl = security_vtbl;
	mock->iface.mock = mock->unknown.mock = mock->security.mock = mock;
	mock->name = name;
	mock->iid = iid;
	mock->ref = 1;
	mock->has_security = TRUE;
	mock->service = RPC_C_AUTHN_WINNT;
	mock->authorization = RPC_C_AUTHZ_NONE;
	mock->level = RPC_C_AUTHN_LEVEL_CALL;
	mock->out_slot = -1;
}

/* A class factory that gives one mock, for the classes that the library creates */

typedef struct { const void *vtbl; Mock *mock; const char *name; } Factory;

static HRESULT STDMETHODCALLTYPE
factory_query_interface (Factory *factory, REFIID iid, void **object)
{
	*object = NULL;
	if (!IsEqualIID (iid, &IID_IUnknown) && !IsEqualIID (iid, &IID_IClassFactory))
		return E_NOINTERFACE;
	*object = factory;
	return S_OK;
}

static ULONG STDMETHODCALLTYPE
factory_ref (Factory *factory)
{
	return 1;
}

static HRESULT STDMETHODCALLTYPE
factory_create (Factory *factory, IUnknown *outer, REFIID iid, void **object)
{
	log_add ("%s:Create", factory->name);
	if (!factory->mock)
		return REGDB_E_CLASSNOTREG;
	return mock_query_interface (&factory->mock->iface, iid, object);
}

static HRESULT STDMETHODCALLTYPE
factory_lock (Factory *factory, BOOL lock)
{
	return S_OK;
}

static const void *const factory_vtbl [] = { factory_query_interface, factory_ref, factory_ref, factory_create, factory_lock };

/* IMarshal at the address of IUnknown, for the objects whose class counts */

static CLSID unmarshal_class;

static HRESULT STDMETHODCALLTYPE
marshal_get_class (Face *face, REFIID iid, void *object, DWORD context, void *context_data, DWORD flags, CLSID *clsid)
{
	log_add ("%s:GetUnmarshalClass(%s,%s,%lu)", face->mock->name, iid_name (iid), object ? "object" : "0", context);
	*clsid = unmarshal_class;
	return S_OK;
}

static const void *const marshal_vtbl [] = { mock_query_interface, mock_add_ref, mock_release, marshal_get_class MARSHAL (ENTRY) };
