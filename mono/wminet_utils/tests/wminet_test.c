/*
 * wminet_utils.dll test
 *
 * wminet_test.exe <library> [rounds]
 *
 * It passes with the library of .NET Framework 4.8.1 on Windows 11, which is
 * where the expected values come from:
 *
 *     wminet_test.exe C:\Windows\Microsoft.NET\Framework64\v4.0.30319\wminet_utils.dll
 *
 * Most tests give fake objects to the library, and look at the calls that these
 * receive. The others use the WMI of the system, and some of them need an
 * elevated process, only one at a time: they store a class in WMI. With a number
 * of rounds, it repeats them to find leaks.
 *
 * With WMINET_NO_EVENTS_IN_STA in the environment, it does not ask for events in
 * a single-threaded apartment: WMI itself hangs there on some systems.
 *
 * Licensed under the MIT license. See LICENSE file in the project root for full license information.
 */

#include "mock.h"

static HMODULE dll;
static BOOL is_microsoft;	/* do not make the calls that crash the library of .NET Framework */

#define V(x) ((T) (x))
#define UNTOUCHED ((void *) (ULONG_PTR) 0x55)
#define NO_ERROR_INFO ((IErrorInfo *) (LONG_PTR) -1)
#define CALL(name, ...) ({ T args_ [] = { __VA_ARGS__ }; call_library (name, ARRAYSIZE (args_), args_); })

static HRESULT
call_library (const char *name, int count, const T *a)
{
	void *function = (void *) GetProcAddress (dll, name);

	if (!function) {
		printf ("%s is missing\n", name);
		return 0xdeadbeef;
	}
#define F(...) ((HRESULT (WINAPI *) (__VA_ARGS__)) function)
	switch (count) {
	case 1: return F (T) (a [0]);
	case 2: return F (T, T) (a [0], a [1]);
	case 3: return F (T, T, T) (a [0], a [1], a [2]);
	case 4: return F (T, T, T, T) (a [0], a [1], a [2], a [3]);
	case 5: return F (T, T, T, T, T) (a [0], a [1], a [2], a [3], a [4]);
	case 6: return F (T, T, T, T, T, T) (a [0], a [1], a [2], a [3], a [4], a [5]);
	case 7: return F (T, T, T, T, T, T, T) (a [0], a [1], a [2], a [3], a [4], a [5], a [6]);
	case 10: return F (T, T, T, T, T, T, T, T, T, T) (a [0], a [1], a [2], a [3], a [4], a [5], a [6], a [7], a [8], a [9]);
	case 11: return F (T, T, T, T, T, T, T, T, T, T, T) (a [0], a [1], a [2], a [3], a [4], a [5], a [6], a [7], a [8], a [9], a [10]);
	}
#undef F
	return 0xdeadbeef;
}

/* Call a method of an interface by its slot */
static HRESULT
call_method (void *object, int slot, int count, const T *a)
{
	void *function = (*(void ***) object) [slot];

#define F(...) ((HRESULT (STDMETHODCALLTYPE *) (void *, ## __VA_ARGS__)) function)
	switch (count) {
	case 0: return ((HRESULT (STDMETHODCALLTYPE *) (void *)) function) (object);
	case 1: return F (T) (object, a [0]);
	case 2: return F (T, T) (object, a [0], a [1]);
	case 3: return F (T, T, T) (object, a [0], a [1], a [2]);
	case 4: return F (T, T, T, T) (object, a [0], a [1], a [2], a [3]);
	case 5: return F (T, T, T, T, T) (object, a [0], a [1], a [2], a [3], a [4]);
	case 6: return F (T, T, T, T, T, T) (object, a [0], a [1], a [2], a [3], a [4], a [5]);
	case 7: return F (T, T, T, T, T, T, T) (object, a [0], a [1], a [2], a [3], a [4], a [5], a [6]);
	}
#undef F
	return 0xdeadbeef;
}

static void
set_context (const char *format, ...)
{
	va_list args;

	va_start (args, format);
	vsnprintf (context, sizeof (context), format, args);
	va_end (args);
}

/* Strings that stay for the whole test. NULL gives NULL. */
static BSTR
text (const WCHAR *string)
{
	static struct { const WCHAR *string; BSTR bstr; } strings [128];
	int i;

	if (!string)
		return NULL;
	for (i = 0; i < (int) ARRAYSIZE (strings) - 1 && strings [i].string; i++)
		if (strings [i].string == string)
			return strings [i].bstr;
	strings [i].string = string;
	return strings [i].bstr = SysAllocString (string);
}

static BOOL
is_elevated (void)
{
	TOKEN_ELEVATION elevation = { 0 };
	HANDLE token;
	DWORD size;

	OpenProcessToken (GetCurrentProcess (), TOKEN_QUERY, &token);
	GetTokenInformation (token, TokenElevation, &elevation, sizeof (elevation), &size);
	CloseHandle (token);
	return elevation.TokenIsElevated != 0;
}

/*
 * The functions that only call a method
 */

typedef struct { const char *name; int slot, count; } Forwarder;

static const Forwarder object_functions [] = {
	{ "GetQualifierSet", 3, 1 }, { "Get", 4, 5 }, { "Put", 5, 4 }, { "Delete", 6, 1 }, { "GetNames", 7, 4 },
	{ "BeginEnumeration", 8, 1 }, { "Next", 9, 5 }, { "EndEnumeration", 10, 0 }, { "GetPropertyQualifierSet", 11, 2 },
	{ "Clone", 12, 1 }, { "GetObjectText", 13, 2 }, { "SpawnDerivedClass", 14, 2 }, { "SpawnInstance", 15, 2 },
	{ "CompareTo", 16, 2 }, { "GetPropertyOrigin", 17, 2 }, { "InheritsFrom", 18, 1 }, { "GetMethod", 19, 4 },
	{ "PutMethod", 20, 4 }, { "DeleteMethod", 21, 1 }, { "BeginMethodEnumeration", 22, 1 }, { "NextMethod", 23, 4 },
	{ "EndMethodEnumeration", 24, 0 }, { "GetMethodQualifierSet", 25, 2 }, { "GetMethodOrigin", 26, 2 },
	{ "GetPropertyHandle", 27, 3 }, { "WritePropertyValue", 28, 3 }, { "ReadPropertyValue", 29, 4 }, { "ReadDWORD", 30, 2 },
	{ "WriteDWORD", 31, 2 }, { "ReadQWORD", 32, 2 }, { "GetPropertyInfoByHandle", 34, 3 }, { "Lock", 35, 1 }, { "Unlock", 36, 1 },
};

static const Forwarder qualifier_functions [] = {
	{ "QualifierSet_Get", 3, 4 }, { "QualifierSet_Put", 4, 3 }, { "QualifierSet_Delete", 5, 1 }, { "QualifierSet_GetNames", 6, 2 },
	{ "QualifierSet_BeginEnumeration", 7, 1 }, { "QualifierSet_Next", 8, 4 }, { "QualifierSet_EndEnumeration", 9, 0 },
};

static const Forwarder threading_functions [] = { { "GetCurrentApartmentType", 3, 1 } };

static void
test_forwarders (const Forwarder *functions, int count, const void *vtbl, const IID *iid)
{
	static const HRESULT results [] = { S_OK, S_FALSE, 0x47701, WBEM_E_NOT_FOUND };
	static const T values [] = { 0x101, 0x102, 0x103, 0x104, 0x105 };
	char expected [128];
	T args [7];
	Mock mock;
	int i, j, length;

	for (i = 0; i < count; i++) {
		set_context ("%s: ", functions [i].name);
		for (j = 0; j < (int) ARRAYSIZE (results); j++) {
			mock_init (&mock, "O", vtbl, iid);
			mock.hr = results [j];
			/* The number of the function in the vtable is not used. */
			args [0] = j == 0 ? functions [i].slot : j == 1 ? 0 : j == 2 ? 99 : (T) -1;
			args [1] = V (&mock.iface);
			memcpy (args + 2, values, sizeof (values));
			ok_hr (call_library (functions [i].name, functions [i].count + 2, args), results [j]);
			length = sprintf (expected, "O:%d(%.*s)", functions [i].slot, functions [i].count * 4 - !!functions [i].count, "101,102,103,104,105");
			ok (length > 0 && mock.ref == 1, "%ld references\n", mock.ref);
			ok_log (expected);
		}
	}
}

static void
test_write_values (void)
{
	HRESULT (WINAPI *write_qword) (int, void *, LONG, ULONGLONG) = (void *) GetProcAddress (dll, "WriteQWORD");
	HRESULT (WINAPI *write_single) (int, void *, LONG, FLOAT) = (void *) GetProcAddress (dll, "WriteSingle");
	HRESULT (WINAPI *write_double) (int, void *, LONG, DOUBLE) = (void *) GetProcAddress (dll, "WriteDouble");
	Mock mock;

	set_context ("values: ");
	mock_init (&mock, "O", OBJECT_vtbl, &IID_IWbemObjectAccess);
	mock.hr = 0x47701;
	ok_hr (write_single (0, &mock.iface, 0x101, 1.5f), 0x47701);
	ok_log ("O:31(101,3fc00000)");
	/* unsigned long has 32 bits */
	ok_hr (write_qword (0, &mock.iface, 0x101, 0x1122334455667788ull), 0x47701);
	ok_log (sizeof (void *) == 8 ? "O:33(101,55667788)" : "O:33(101,55667788,11223344)");
	ok_hr (write_double (0, &mock.iface, 0x101, 1.5), 0x47701);
	ok_log (sizeof (void *) == 8 ? "O:33(101,0)" : "O:33(101,0,3ff80000)");
}

/*
 * The Bless functions
 */

#define QUERY "S:QI(IClientSecurity) S:Query(iface) "
#define SET(proxy, args) "S:QI(IClientSecurity) S:Set(" proxy "," args ")"
#define SET_BOTH(args) "S:QI(IUnknown) " SET ("iface", args) " " SET ("unknown", args)
#define SET_ONE(args) QUERY "S:QI(IUnknown) " SET ("iface", args)

static const struct {
	const WCHAR *user, *password, *authority;
	int authn_level;
	HRESULT hr;
	const char *log;
} bless_tests [] = {
	{ NULL, NULL, NULL, 6, S_OK, SET_ONE ("10,0,0,6,3,0,20") },
	{ NULL, NULL, NULL, -1, S_OK, SET_ONE ("10,0,0,3,3,0,20") },
	{ NULL, NULL, NULL, 0, S_OK, SET_ONE ("10,0,0,0,3,0,20") },
	{ NULL, NULL, NULL, 99, S_OK, SET_ONE ("10,0,0,99,3,0,20") },
	{ L"", L"", L"", 6, S_OK, SET_ONE ("10,0,0,6,3,0,20") },
	{ NULL, L"pw", NULL, 6, S_OK, SET_ONE ("10,0,0,6,3,0,20") },
	{ L"usr", L"pw", NULL, 6, S_OK, SET_BOTH ("9,0,default,6,3,{'usr',0,'pw',2},0") },
	{ L"usr", NULL, NULL, 6, S_OK, SET_BOTH ("9,0,default,6,3,{'usr',0,0,2},0") },
	{ L"usr", L"", NULL, 6, S_OK, SET_BOTH ("9,0,default,6,3,{'usr',0,'',2},0") },
	{ L"D\\usr", L"pw", NULL, 6, S_OK, SET_BOTH ("9,0,default,6,3,{'usr','D','pw',2},0") },
	{ L"D\\usr", L"pw", NULL, -1, S_OK, QUERY SET_BOTH ("9,0,default,3,3,{'usr','D','pw',2},0") },
	{ L"\\usr", L"pw", NULL, 6, S_OK, SET_BOTH ("9,0,default,6,3,{'usr','','pw',2},0") },
	{ L"D\\", L"pw", NULL, 6, S_OK, SET_BOTH ("9,0,default,6,3,{0,'D','pw',2},0") },
	{ L"\\", L"pw", NULL, 6, S_OK, SET_BOTH ("9,0,default,6,3,{0,'','pw',2},0") },
	{ L"A\\B\\usr", L"pw", NULL, 6, S_OK, SET_BOTH ("9,0,default,6,3,{'B\\usr','A','pw',2},0") },
	{ L"usr@d.example", L"pw", NULL, 6, S_OK, SET_BOTH ("9,0,default,6,3,{'usr@d.example',0,'pw',2},0") },
	{ L"usr", L"pw", L"NTLMDOMAIN:x", 6, S_OK, SET_BOTH ("9,0,default,6,3,{'usr','x','pw',2},0") },
	{ L"usr", L"pw", L"ntlmdomain:x", 6, S_OK, SET_BOTH ("9,0,default,6,3,{'usr','x','pw',2},0") },
	{ L"usr", L"pw", L"NTLMDOMAIN:", 6, S_OK, SET_BOTH ("9,0,default,6,3,{'usr',0,'pw',2},0") },
	{ L"D\\usr", L"pw", L"NTLMDOMAIN:", 6, S_OK, SET_BOTH ("9,0,default,6,3,{'usr','D','pw',2},0") },
	{ L"D\\usr", L"pw", L"NTLMDOMAIN:x", 6, E_INVALIDARG, "" },
	{ L"x\\usr", L"pw", L"NTLMDOMAIN:x", 6, E_INVALIDARG, "" },
	{ L"usr", L"pw", L"KERBEROS:host/srv", 6, S_OK, SET_BOTH ("9,0,'host/srv',6,3,{'usr',0,'pw',2},0") },
	{ L"D\\usr", L"pw", L"Kerberos:host/srv", 6, S_OK, SET_BOTH ("9,0,'host/srv',6,3,{'usr','D','pw',2},0") },
	{ L"usr", L"pw", L"KERBEROS:", 6, S_OK, SET_BOTH ("9,0,'',6,3,{'usr',0,'pw',2},0") },
	{ L"usr", L"pw", L"x", 6, E_INVALIDARG, "" },
	{ L"usr", L"pw", L"NTLMDOMAIN", 6, E_INVALIDARG, "" },
	{ L"usr", L"pw", L" NTLMDOMAIN:x", 6, E_INVALIDARG, "" },
	{ L"usr", L"pw", L"NEGOTIATE:x", 6, E_INVALIDARG, "" },
	{ L"usr", L"pw", L"x", -1, E_INVALIDARG, "S:QI(IClientSecurity) S:Query(iface)" },
	{ NULL, NULL, L"x", 6, E_INVALIDARG, "" },
	{ NULL, NULL, L"NTLMDOMAIN:x", 6, S_OK, "S:QI(IUnknown) " SET ("iface", "9,0,default,6,3,0,20") },
	{ NULL, NULL, L"KERBEROS:host/srv", 6, S_OK, "S:QI(IUnknown) " SET ("iface", "9,0,'host/srv',6,3,0,20") },
	{ L"", NULL, L"KERBEROS:host/srv", -1, S_OK, SET_ONE ("9,0,'host/srv',3,3,0,20") },
};

/* An IUnknown without IClientSecurity */
static HRESULT STDMETHODCALLTYPE
insecure_query_interface (Face *face, REFIID iid, void **object)
{
	if (!IsEqualIID (iid, &IID_IClientSecurity))
		return mock_query_interface (face, iid, object);
	log_add ("%s:QI2(IClientSecurity)", face->mock->name);
	*object = NULL;
	return E_NOINTERFACE;
}
static const void *const insecure_vtbl [] = { insecure_query_interface, mock_add_ref, mock_release };

static void
test_bless (const char *name)
{
	static const DWORD services [] = { 0, 1, 9, 14, 16, 17, 68, 100, RPC_C_AUTHN_DEFAULT };
	char expected [200];
	Mock mock;
	int i;

#define BLESS(user, authority, imp, authn) CALL (name, V (&mock.iface), V (text (user)), 0, V (text (authority)), imp, (UINT) (authn))
	set_context ("%s(NULL): ", name);
	ok_hr (CALL (name, 0, 0, 0, 0, 3, 6), E_INVALIDARG);

	for (i = 0; i < (int) ARRAYSIZE (bless_tests); i++) {
		set_context ("%s %d: ", name, i);
		mock_init (&mock, "S", SERVICES_vtbl, &IID_IWbemServices);
		mock.level = 3;
		ok_hr (CALL (name, V (&mock.iface), V (text (bless_tests [i].user)), V (text (bless_tests [i].password)), V (text (bless_tests [i].authority)), 3, (UINT) bless_tests [i].authn_level), bless_tests [i].hr);
		ok (mock.ref == 1, "%ld references\n", mock.ref);
		ok_log (bless_tests [i].log);
	}

	set_context ("%s: ", name);
	for (i = 0; i < (int) ARRAYSIZE (services); i++) {
		/* The current service stays, with the default principal */
		mock_init (&mock, "S", SERVICES_vtbl, &IID_IWbemServices);
		mock.service = services [i];
		mock.authorization = 2;
		ok_hr (BLESS (NULL, NULL, 7, 5), S_OK);
		sprintf (expected, SET_ONE ("%ld,2,default,5,7,0,20"), (LONG) services [i]);
		ok_log (expected);
	}

	/* The object cannot give its security */
	mock_init (&mock, "S", SERVICES_vtbl, &IID_IWbemServices);
	mock.query_hr = E_ACCESSDENIED;
	ok_hr (BLESS (NULL, NULL, 3, -1), S_OK);
	ok_log (SET_ONE ("-1,0,default,2,3,0,20"));
	ok_hr (BLESS (L"usr", NULL, 3, -1), S_OK);
	ok_log (QUERY SET_BOTH ("9,0,default,2,3,{'usr',0,0,2},0"));

	/* Neither can it take one */
	mock.has_security = FALSE;
	ok_hr (BLESS (NULL, NULL, 3, 6), E_NOINTERFACE);
	ok_log ("S:QI(IClientSecurity) S:QI(IUnknown) S:QI(IClientSecurity)");
	ok_hr (BLESS (L"usr", NULL, 3, 6), E_NOINTERFACE);
	ok_log ("S:QI(IUnknown) S:QI(IClientSecurity)");

	/* Errors of SetBlanket: the second one is made all the same */
	mock_init (&mock, "S", SERVICES_vtbl, &IID_IWbemServices);
	mock.set_hr = E_ABORT;
	ok_hr (BLESS (NULL, NULL, 3, 6), E_ABORT);
	ok_log (SET_ONE ("10,0,0,6,3,0,20"));
	ok_hr (BLESS (L"usr", NULL, 3, 6), E_ABORT);
	ok_log (SET_BOTH ("9,0,default,6,3,{'usr',0,0,2},0"));
	mock.set_unknown_hr = E_ACCESSDENIED;
	ok_hr (BLESS (L"usr", NULL, 3, 6), E_ABORT);
	mock.set_hr = E_NOINTERFACE;
	log_text [0] = 0;
	ok_hr (BLESS (L"usr", NULL, 3, 6), E_NOINTERFACE);
	ok_log (SET_BOTH ("9,0,default,6,3,{'usr',0,0,2},0"));
	mock.set_hr = S_OK;
	ok_hr (BLESS (L"usr", NULL, 3, 6), E_ACCESSDENIED);
	mock.set_hr = 0x47702;
	mock.set_unknown_hr = 0x47703;
	ok_hr (BLESS (L"usr", NULL, 3, 6), 0x47703);
	ok_hr (BLESS (NULL, NULL, 3, 6), S_OK);
	log_text [0] = 0;
	mock.unknown.vtbl = insecure_vtbl;
	mock.set_hr = S_OK;
	ok_hr (BLESS (L"usr", NULL, 3, 6), S_OK);
	ok_log ("S:QI(IUnknown) " SET ("iface", "9,0,default,6,3,{'usr',0,0,2},0") " S:QI2(IClientSecurity)");
	ok (mock.ref == 1, "%ld references\n", mock.ref);
#undef BLESS
}

/*
 * The functions that return an object
 */

typedef struct { const char *name; int slot, args; BOOL is_put; } ResultFunction;

static const ResultFunction result_functions [] = {
	{ "CreateInstanceEnumWmi", 18, 3 }, { "CreateClassEnumWmi", 12, 3 }, { "ExecQueryWmi", 20, 4 }, { "ExecNotificationQueryWmi", 22, 4 },
	{ "PutInstanceWmi", 14, 3, TRUE }, { "PutClassWmi", 8, 3, TRUE }, { "CloneEnumWbemClassObject", 6, 0 },
};

static HRESULT
call_result_function (const ResultFunction *function, void *object, void *out, const WCHAR *user, const WCHAR *authority)
{
	T args [11] = { 0x101, 0x102, 0x103, 0x104 };
	int i = function->args;

	args [i++] = V (out);
	args [i++] = 6;
	args [i++] = 3;
	args [i++] = V (object);
	args [i++] = V (text (user));
	args [i++] = V (text (L"pw"));
	args [i++] = V (text (authority));
	return call_library (function->name, i, args);
}

/* The mocks for one of these functions. The inner object is R. */
static void
init_result_mocks (const ResultFunction *function, Mock *object, Mock *result)
{
	if (function->args)
		mock_init (object, "S", SERVICES_vtbl, &IID_IWbemServices);
	else
		mock_init (object, "S", ENUMERATOR_vtbl, &IID_IEnumWbemClassObject);
	if (function->is_put)
		mock_init (result, "R", RESULT_vtbl, &IID_IWbemCallResult);
	else
		mock_init (result, "R", ENUMERATOR_vtbl, &IID_IEnumWbemClassObject);
	object->out_slot = function->slot;
	object->out_arg = function->args;
	object->out = result;
}

#define R_SET "R:QI(IClientSecurity) R:Query(iface) R:QI(IUnknown) R:QI(IClientSecurity) R:Set(iface,10,0,0,6,3,0,20)"
#define R_SET_USER "R:QI(IUnknown) R:QI(IClientSecurity) R:Set(iface,9,0,default,6,3,{'usr','D','pw',2},0) R:QI(IClientSecurity) R:Set(unknown,9,0,default,6,3,{'usr','D','pw',2},0)"

static void
test_result_function (const ResultFunction *function)
{
	char call [64], expected [512];
	Mock object, result;
	IUnknown *out;
	int mode;

	sprintf (call, "S:%d(%.*sout)", function->slot, function->args * 4, "101,102,103,104,");
	for (mode = 0; mode < 13; mode++) {
		HRESULT expected_hr = S_OK, hr;
		const char *log = R_SET;
		const WCHAR *user = NULL, *authority = NULL;

		set_context ("%s %d: ", function->name, mode);
		init_result_mocks (function, &object, &result);
		out = UNTOUCHED;
		switch (mode) {
		case 0: break;
		case 1: user = L"D\\usr"; log = R_SET_USER; break;
		case 2: result.has_security = FALSE; expected_hr = E_NOINTERFACE; log = "R:QI(IClientSecurity) R:QI(IUnknown) R:QI(IClientSecurity)"; break;
		case 3: object.hr = expected_hr = WBEM_E_FAILED; log = ""; break;	/* fails, and gives an object */
		case 4: object.hr = WBEM_E_FAILED; object.out = NULL; expected_hr = WBEM_E_FAILED; log = ""; break;
		case 5: object.hr = 0x47704; break;
		case 6: object.out = NULL; expected_hr = function->is_put ? S_OK : E_INVALIDARG; log = ""; break;
		case 7: result.set_hr = expected_hr = E_ACCESSDENIED; break;
		case 8: user = L"D\\usr"; result.set_unknown_hr = expected_hr = E_ACCESSDENIED; log = R_SET_USER; break;
		case 9: authority = L"bad"; expected_hr = E_INVALIDARG; log = ""; break;
		case 10: result.set_hr = 0x47705; break;
		case 11: user = L"D\\usr"; result.set_unknown_hr = 0x47706; log = R_SET_USER; expected_hr = S_OK; break;
		case 12: object.out = NULL; object.hr = 0x47704; expected_hr = function->is_put ? 0x47704 : E_INVALIDARG; log = ""; break;
		}
		hr = call_result_function (function, &object.iface, &out, user, authority);
		ok (hr == expected_hr, "returned 0x%08lx, expected 0x%08lx\n", hr, expected_hr);
		sprintf (expected, "%s%s%s", call, *log ? " " : "", log);
		ok_log (expected);
		ok (object.ref == 1, "%ld references to the object\n", object.ref);
		if (FAILED (expected_hr) || !object.out) {
			ok (!out, "out is %p\n", out);
		} else {
			ok (out && out != UNTOUCHED && out != (IUnknown *) &result.iface, "out is %p, inner object %p\n", out, &result.iface);
			if (out && out != UNTOUCHED)
				ok (IUnknown_Release (out) == 0, "references left\n");
		}
		ok (result.ref == 1, "%ld references to the result\n", result.ref);
	}

	set_context ("%s: ", function->name);
	out = UNTOUCHED;
	ok_hr (call_result_function (function, NULL, &out, NULL, NULL), E_INVALIDARG);
	ok (out == UNTOUCHED, "out is %p\n", out);

	init_result_mocks (function, &object, &result);
	if (function->is_put) {
		object.hr = 0x47704;
		ok_hr (call_result_function (function, &object.iface, NULL, NULL, NULL), 0x47704);
		sprintf (expected, "S:%d(101,102,103,0)", function->slot);
		ok_log (expected);
	} else if (!is_microsoft) {
		ok_hr (call_result_function (function, &object.iface, NULL, NULL, NULL), E_INVALIDARG);
		ok_log ("");
	}
	ok (result.ref == 1, "%ld references to the result\n", result.ref);
}

/*
 * The objects that these functions give
 */

/* Check what QueryInterface gives from every interface of a wrapper */
static void
check_interfaces (void *wrapper, const IID *iid, BOOL has_security)
{
	static const IID *const others [] = {
		&IID_IWbemServices, &IID_IEnumWbemClassObject, &IID_IWbemCallResult, &IID_IWbemObjectSink, &IID_IErrorInfo, &IID_IMarshal, &IID_IMultiQI,
		&IID_ProxyManager, &IID_ManagedObject, &IID_Agile, &IID_ISupportErrorInfo, &IID_IWbemClassObject, &IID_IDispatch,
	};
	IUnknown *faces [3] = { wrapper, NULL, NULL }, *object, *identity;
	int i, j;

	ok_hr (IUnknown_QueryInterface ((IUnknown *) wrapper, &IID_IUnknown, (void **) &faces [1]), S_OK);
	if (has_security)
		ok_hr (IUnknown_QueryInterface ((IUnknown *) wrapper, &IID_IClientSecurity, (void **) &faces [2]), S_OK);
	for (i = 0; i < 2 + has_security; i++) {
		ok_hr (IUnknown_QueryInterface (faces [i], &IID_IUnknown, (void **) &identity), S_OK);
		ok (identity == faces [1], "face %d has another identity\n", i);
		IUnknown_Release (identity);
		log_text [0] = 0;
		for (j = 0; j < (int) ARRAYSIZE (others); j++) {
			if (IsEqualIID (others [j], iid))
				continue;
			object = UNTOUCHED;
			ok_hr (IUnknown_QueryInterface (faces [i], others [j], (void **) &object), E_NOINTERFACE);
			ok (!object, "%s: %p\n", iid_name (others [j]), object);
		}
		/* The inner object is not asked */
		ok_log ("");
		ok_hr (IUnknown_QueryInterface (faces [i], iid, (void **) &object), S_OK);
		/* Each pointer has its own reference count */
		ok (object != wrapper, "same pointer\n");
		ok (IUnknown_AddRef (object) == 2, "wrong count\n");
		ok (IUnknown_Release (object) == 1, "wrong count\n");
		ok (IUnknown_Release (object) == 0, "wrong count\n");
		object = UNTOUCHED;
		if (!has_security) {
			ok_hr (IUnknown_QueryInterface (faces [i], &IID_IClientSecurity, (void **) &object), E_NOINTERFACE);
			ok (!object, "object %p\n", object);
		}
		log_text [0] = 0;
		if (!is_microsoft) {
			ok_hr (IUnknown_QueryInterface (faces [i], &IID_IUnknown, NULL), E_POINTER);
			ok_hr (IUnknown_QueryInterface (faces [i], iid, NULL), E_POINTER);
		}
	}
	if (faces [2])
		ok (IUnknown_Release (faces [2]) == 0, "references left to the security\n");
	IUnknown_Release (faces [1]);
	log_text [0] = 0;
}

static void
check_security (void *wrapper, Mock *inner)
{
	IClientSecurity *security;
	IUnknown *copy;
	char expected [128];
	DWORD service = 0;

	ok_hr (IUnknown_QueryInterface ((IUnknown *) wrapper, &IID_IClientSecurity, (void **) &security), S_OK);
	log_text [0] = 0;
	/* The proxy argument is given as it is */
	ok_hr (IClientSecurity_QueryBlanket (security, (IUnknown *) &inner->iface, &service, NULL, NULL, NULL, NULL, NULL, NULL), S_OK);
	ok (service == RPC_C_AUTHN_WINNT, "service %lu\n", service);
	sprintf (expected, "%s:Query(iface)", inner->name);
	ok_log (expected);
	ok_hr (IClientSecurity_SetBlanket (security, (IUnknown *) (ULONG_PTR) 0x1234, 1, 2, NULL, 4, 5, NULL, 6), S_OK);
	sprintf (expected, "%s:Set(1234,1,2,0,4,5,0,6)", inner->name);
	ok_log (expected);
	ok_hr (IClientSecurity_CopyProxy (security, (IUnknown *) (ULONG_PTR) 0x1234, &copy), E_NOTIMPL);
	sprintf (expected, "%s:Copy(1234)", inner->name);
	ok_log (expected);
	ok (IClientSecurity_Release (security) == 0, "references left\n");
}

typedef struct {
	int slot, count;
	int out, out2;		/* the arguments that receive an object, or -1 */
	const IID *iid, *iid2;	/* what it is when it is wrapped, or NULL */
} Method;

static const Method services_methods [] = {
	{ 3, 5, 3, 4, &IID_IWbemServices, &IID_IWbemCallResult }, { 4, 1, -1, -1 }, { 5, 2, 1, -1, &IID_IWbemObjectSink },
	{ 6, 5, 3, 4, NULL, &IID_IWbemCallResult }, { 7, 4, -1, -1 }, { 8, 4, 3, -1 }, { 9, 4, -1, -1 }, { 10, 4, 3, -1, &IID_IWbemCallResult },
	{ 11, 4, -1, -1 }, { 12, 4, 3, -1 }, { 13, 4, -1, -1 }, { 14, 4, 3, -1 }, { 15, 4, -1, -1 }, { 16, 4, 3, -1, &IID_IWbemCallResult },
	{ 17, 4, -1, -1 }, { 18, 4, 3, -1 }, { 19, 4, -1, -1 }, { 20, 5, 4, -1 }, { 21, 5, -1, -1 }, { 22, 5, 4, -1 }, { 23, 5, -1, -1 },
	{ 24, 7, 5, 6, NULL, &IID_IWbemCallResult }, { 25, 6, -1, -1 },
};
/* Skip of the library of .NET Framework crashes */
static const Method enumerator_methods [] = { { 3, 0, -1, -1 }, { 4, 4, -1, -1 }, { 5, 2, -1, -1 }, { 6, 1, 0, -1 }, { 7, 2, -1, -1 } };
static const Method result_methods [] = { { 3, 2, 1, -1 }, { 4, 2, -1, -1 }, { 5, 2, 1, -1, &IID_IWbemServices }, { 6, 2, -1, -1 } };
static const Method error_info_methods [] = { { 3, 1, -1, -1 }, { 4, 1, -1, -1 }, { 5, 1, -1, -1 }, { 6, 1, -1, -1 }, { 7, 1, -1, -1 } };
static const Method sink_methods [] = { { 3, 2, -1, -1 }, { 4, 4, -1, -1 } };

static const void *
vtbl_of (const IID *iid)
{
	return iid == &IID_IWbemServices ? SERVICES_vtbl : iid == &IID_IWbemObjectSink ? SINK_vtbl : iid == &IID_IWbemCallResult ? RESULT_vtbl : ENUMERATOR_vtbl;
}

static void check_methods (void *wrapper, Mock *inner, const Method *methods, int count);

static void
check_out (IUnknown *out, Mock *mock, const IID *iid)
{
	if (!iid) {
		ok (out == (IUnknown *) &mock->iface, "%s: out is %p, not %p\n", mock->name, out, &mock->iface);
	} else {
		ok (out && out != UNTOUCHED && out != (IUnknown *) &mock->iface, "%s: out is %p\n", mock->name, out);
		if (!out || out == UNTOUCHED)
			return;
		check_interfaces (out, iid, TRUE);
		if (iid == &IID_IWbemObjectSink)
			check_methods (out, mock, sink_methods, ARRAYSIZE (sink_methods));
	}
	IUnknown_Release (out);
	ok (mock->ref == 1, "%s: %ld references\n", mock->name, mock->ref);
}

static void
check_methods (void *wrapper, Mock *inner, const Method *methods, int count)
{
	static const HRESULT results [] = { S_OK, 0x47709, WBEM_E_FAILED };
	char expected [128];
	Mock first, second;
	IUnknown *out, *out2;
	T args [7];
	int i, j, k, length;

	for (i = 0; i < count; i++) {
		const Method *method = &methods [i];

		if (is_microsoft && methods == enumerator_methods && method->slot == 7)
			continue;
		/* j: what the method returns, then no object, then no pointer for the first or for the second */
		for (j = 0; j < 6; j++) {
			BOOL no_out = j == 4 || method->out < 0, no_out2 = j == 5 || method->out2 < 0;

			if (is_microsoft && no_out && method->out >= 0 && method->iid && method->out2 < 0 && method->slot == 5)
				continue;
			set_context ("%s method %d case %d: ", inner->name, method->slot, j);
			mock_init (&first, "X", vtbl_of (method->iid), method->iid ? method->iid : &IID_IStream);
			mock_init (&second, "Y", vtbl_of (method->iid2), method->iid2 ? method->iid2 : &IID_IStream);
			out = out2 = UNTOUCHED;
			for (k = 0; k < method->count; k++)
				args [k] = 0x101 + k;
			if (method->out >= 0)
				args [method->out] = no_out ? 0 : V (&out);
			if (method->out2 >= 0)
				args [method->out2] = no_out2 ? 0 : V (&out2);
			inner->hr = j < 3 ? results [j] : S_OK;
			inner->out_slot = method->out >= 0 ? method->slot : -1;
			inner->out_arg = method->out;
			inner->out2_arg = method->out2 >= 0 ? method->out2 : 0;
			inner->out = j == 3 ? NULL : &first;
			inner->out2 = j == 3 ? NULL : &second;

			ok_hr (call_method (wrapper, method->slot, method->count, args), inner->hr);
			length = sprintf (expected, "%s:%d(", inner->name, method->slot);
			for (k = 0; k < method->count; k++)
				length += sprintf (expected + length, k ? ",%s" : "%s", k == method->out ? no_out ? "0" : "out" : k == method->out2 ? no_out2 ? "0" : "out" : pointer_name (inner, (void *) (ULONG_PTR) (0x101 + k)));
			strcpy (expected + length, ")");
			ok_log (expected);

			if (no_out || j == 3)
				ok (out == (no_out ? UNTOUCHED : NULL), "out is %p\n", out);
			else
				check_out (out, &first, method->iid);
			if (no_out2 || j == 3)
				ok (out2 == (no_out2 ? UNTOUCHED : NULL), "second out is %p\n", out2);
			else
				check_out (out2, &second, method->iid2);
		}
	}
	inner->hr = S_OK;
	inner->out_slot = -1;
	inner->out2_arg = 0;
}

static void
test_wrappers (void)
{
	Mock object, result;
	IUnknown *out, *identity;
	int i;

	for (i = 0; i < (int) ARRAYSIZE (result_functions); i++) {
		const ResultFunction *function = &result_functions [i];

		set_context ("wrapper of %s: ", function->name);
		init_result_mocks (function, &object, &result);
		out = NULL;
		ok_hr (call_result_function (function, &object.iface, &out, NULL, NULL), S_OK);
		if (!out)
			continue;
		log_text [0] = 0;
		ok (result.ref == 3, "%ld inner references\n", result.ref);
		check_interfaces (out, result.iid, TRUE);
		check_security (out, &result);
		ok (result.ref == 3, "%ld inner references\n", result.ref);
		if (function->is_put)
			check_methods (out, &result, result_methods, ARRAYSIZE (result_methods));
		else
			check_methods (out, &result, enumerator_methods, ARRAYSIZE (enumerator_methods));

		/* The identity keeps the inner object */
		set_context ("references of %s: ", function->name);
		ok_hr (IUnknown_QueryInterface (out, &IID_IUnknown, (void **) &identity), S_OK);
		ok (IUnknown_AddRef (out) == 2, "wrong count\n");
		ok (IUnknown_Release (out) == 1, "wrong count\n");
		ok (IUnknown_Release (out) == 0, "references left\n");
		ok (result.ref == 2, "%ld inner references\n", result.ref);
		ok_hr (IUnknown_QueryInterface (identity, result.iid, (void **) &out), S_OK);
		ok (result.ref == 3, "%ld inner references\n", result.ref);
		IUnknown_Release (out);
		ok (IUnknown_Release (identity) == 0, "references left to the identity\n");
		ok (result.ref == 1, "%ld inner references\n", result.ref);
		log_text [0] = 0;
	}
}

/*
 * ConnectServerWmi, with a fake IWbemLocator
 */

#define CONNECT "Locator:Create L:QI(IWbemLocator) "

static void
test_connect (void)
{
	Factory factory = { factory_vtbl, NULL, "Locator" };
	Mock locator, services;
	char call [128], expected [512];
	IUnknown *out;
	DWORD cookie;
	int mode;

	set_context ("ConnectServerWmi: ");
	factory.mock = &locator;
	ok_hr (CoRegisterClassObject (&CLSID_WbemLocator, (IUnknown *) &factory, CLSCTX_INPROC_SERVER, REGCLS_MULTIPLEUSE, &cookie), S_OK);
	for (mode = 0; mode < 9; mode++) {
		const WCHAR *user = NULL, *authority = NULL;
		const char *log = "S:QI(IClientSecurity) S:Query(iface) S:QI(IUnknown) S:QI(IClientSecurity) S:Set(iface,10,0,0,6,3,0,20)";
		HRESULT expected_hr = S_OK, hr;

		set_context ("ConnectServerWmi %d: ", mode);
		mock_init (&locator, "L", LOCATOR_vtbl, &IID_IWbemLocator);
		mock_init (&services, "S", SERVICES_vtbl, &IID_IWbemServices);
		locator.out_slot = 3;
		locator.out_arg = 7;
		locator.out = &services;
		out = UNTOUCHED;
		switch (mode) {
		case 0: break;
		case 1: user = L"D\\usr"; log = SET_BOTH ("9,0,default,6,3,{'usr','D','pw',2},0"); break;
		case 2: services.has_security = FALSE; expected_hr = E_NOINTERFACE; log = "S:QI(IClientSecurity) S:QI(IUnknown) S:QI(IClientSecurity)"; break;
		case 3: locator.hr = expected_hr = WBEM_E_FAILED; locator.out = NULL; log = ""; break;
		case 4: locator.hr = expected_hr = WBEM_E_FAILED; log = ""; break;
		case 5: locator.hr = 0x47704; break;
		case 6: locator.out = NULL; expected_hr = E_INVALIDARG; log = ""; break;
		case 7: services.set_hr = expected_hr = E_ACCESSDENIED; break;
		case 8: authority = L"bad"; expected_hr = E_INVALIDARG; log = ""; break;
		}
		/* The implementation levels come in the other order */
		hr = CALL ("ConnectServerWmi", 0x101, V (text (user)), V (text (L"pw")), 0x104, 0x105, V (text (authority)), 0x107, V (&out), 3, 6);
		ok (hr == expected_hr, "returned 0x%08lx, expected 0x%08lx\n", hr, expected_hr);
		sprintf (call, "L:3(101,%lx,%lx,104,105,%lx,107,out)", (unsigned long) (ULONG_PTR) text (user), (unsigned long) (ULONG_PTR) text (L"pw"), (unsigned long) (ULONG_PTR) text (authority));
		sprintf (expected, CONNECT "%s%s%s", call, *log ? " " : "", log);
		ok_log (expected);
		ok (locator.ref == 1, "%ld references to the locator\n", locator.ref);
		if (SUCCEEDED (expected_hr)) {
			ok (out && out != UNTOUCHED && out != (IUnknown *) &services.iface, "out is %p\n", out);
			if (mode == 0) {
				ok (services.ref == 3, "%ld inner references\n", services.ref);
				check_interfaces (out, &IID_IWbemServices, TRUE);
				check_security (out, &services);
				check_methods (out, &services, services_methods, ARRAYSIZE (services_methods));
				set_context ("ConnectServerWmi: ");
			}
			ok (IUnknown_Release (out) == 0, "references left\n");
		} else {
			ok (!out, "out is %p\n", out);
		}
		ok (services.ref == 1, "%ld references to the services\n", services.ref);
	}

	/* No locator */
	set_context ("ConnectServerWmi without locator: ");
	mock_init (&locator, "L", LOCATOR_vtbl, &IID_IStream);
	out = UNTOUCHED;
	ok_hr (CALL ("ConnectServerWmi", 0, 0, 0, 0, 0, 0, 0, V (&out), 3, 6), E_NOINTERFACE);
	ok (out == UNTOUCHED, "out is %p\n", out);
	ok_log ("Locator:Create L:QI(IWbemLocator)");
	if (!is_microsoft)
		ok_hr (CALL ("ConnectServerWmi", 0, 0, 0, 0, 0, 0, 0, 0, 3, 6), E_INVALIDARG);
	CoRevokeClassObject (cookie);
}

/*
 * Initialize and GetErrorInfo
 */

static IErrorInfo *
get_error_info (void)
{
	IErrorInfo * (WINAPI *function) (void) = (void *) GetProcAddress (dll, "GetErrorInfo");

	return function ();
}

static void
test_error_info (void)
{
	static const CLSID wbem_class_object_proxy = { 0x4590f812, 0x1d3a, 0x11d0, { 0x89, 0x1f, 0x00, 0xaa, 0x00, 0x4b, 0x2e, 0x24 } };
	Mock error;
	IErrorInfo *info;
	int i;

	set_context ("GetErrorInfo: ");
	SetErrorInfo (0, NULL);
	info = get_error_info ();
	ok (info == NO_ERROR_INFO, "info is %p\n", info);

	/* 0: no IMarshal, 1: IMarshal of another class, 2: a WMI object */
	for (i = 0; i < 3; i++) {
		set_context ("GetErrorInfo %d: ", i);
		mock_init (&error, "E", ERRORINFO_vtbl, &IID_IErrorInfo);
		if (i) {
			error.unknown.vtbl = marshal_vtbl;
			error.extra_iid = &IID_IMarshal;
			unmarshal_class = i == 2 ? wbem_class_object_proxy : CLSID_WbemLocator;
		}
		ok_hr (SetErrorInfo (0, (IErrorInfo *) &error.iface), S_OK);
		log_text [0] = 0;
		info = get_error_info ();
		if (i == 2) {
			/* System.Management asks it for IWbemClassObject */
			ok (info == (IErrorInfo *) &error.iface, "info is %p\n", info);
			ok (error.ref == 2, "%ld references\n", error.ref);
			IErrorInfo_Release (info);
		} else {
			ok (info && info != NO_ERROR_INFO && info != (IErrorInfo *) &error.iface, "info is %p\n", info);
			ok (error.ref == 3, "%ld references\n", error.ref);
			check_interfaces (info, &IID_IErrorInfo, FALSE);
			check_methods (info, &error, error_info_methods, ARRAYSIZE (error_info_methods));
			ok (IErrorInfo_Release (info) == 0, "references left\n");
		}
		ok (error.ref == 1, "%ld references\n", error.ref);
		/* It can only be read once */
		info = get_error_info ();
		ok (info == NO_ERROR_INFO, "info is %p\n", info);
		log_text [0] = 0;
	}
}

static void
test_initialize (void)
{
	/* Only the first byte counts */
	static const struct { UINT value; BOOL raw; } values [] = { { 1, TRUE }, { 0, FALSE }, { 2, TRUE }, { 0x100, FALSE }, { 0xff, TRUE }, { 0, FALSE } };
	Mock object, result, error;
	IErrorInfo *info;
	IUnknown *out;
	int i, j;

	for (i = 0; i < (int) ARRAYSIZE (values); i++) {
		set_context ("Initialize(0x%x): ", values [i].value);
		ok_hr (CALL ("Initialize", values [i].value), S_OK);
		for (j = 0; j < (int) ARRAYSIZE (result_functions); j++) {
			init_result_mocks (&result_functions [j], &object, &result);
			ok_hr (call_result_function (&result_functions [j], &object.iface, &out, NULL, NULL), S_OK);
			ok ((out == (IUnknown *) &result.iface) == values [i].raw, "%s: out is %p\n", result_functions [j].name, out);
			IUnknown_Release (out);
			ok (result.ref == 1, "%ld references\n", result.ref);
		}
		mock_init (&error, "E", ERRORINFO_vtbl, &IID_IErrorInfo);
		SetErrorInfo (0, (IErrorInfo *) &error.iface);
		info = get_error_info ();
		ok ((info == (IErrorInfo *) &error.iface) == values [i].raw, "info is %p\n", info);
		IErrorInfo_Release (info);
		ok (error.ref == 1, "%ld references\n", error.ref);
	}
	log_text [0] = 0;
}

/*
 * GetDemultiplexedStub
 */

/* The sink that the fake IUnsecuredApartment received */
static IUnknown *received_sink;
static Mock *created_stub;

static HRESULT STDMETHODCALLTYPE
apartment_create_stub (Face *face, IUnknown *object, IUnknown **stub)
{
	log_add ("%s:CreateObjectStub", face->mock->name);
	received_sink = object;
	if (FAILED (face->mock->hr))
		return face->mock->hr;
	IUnknown_AddRef (object);
	InterlockedIncrement (&created_stub->ref);
	*stub = (IUnknown *) &created_stub->unknown;
	return face->mock->hr;
}
static const void *const create_stub_vtbl [] = { mock_query_interface, mock_add_ref, mock_release, apartment_create_stub };

static void
check_sink (IUnknown *stub, Mock *source)
{
	IWbemClassObject *objects [3] = { (IWbemClassObject *) (ULONG_PTR) 0x201, (IWbemClassObject *) (ULONG_PTR) 0x202, (IWbemClassObject *) (ULONG_PTR) 0x203 };
	IWbemObjectSink *sink = NULL;
	IUnknown *object;

	ok_hr (IUnknown_QueryInterface (stub, &IID_IWbemObjectSink, (void **) &sink), S_OK);
	ok ((IUnknown *) sink == stub, "another pointer\n");
	object = UNTOUCHED;
	ok_hr (IUnknown_QueryInterface (stub, &IID_EventSource, (void **) &object), E_NOINTERFACE);
	ok (!object, "object %p\n", object);
	object = UNTOUCHED;
	ok_hr (IUnknown_QueryInterface (stub, &IID_IMarshal, (void **) &object), E_NOINTERFACE);
	ok (!object, "object %p\n", object);
	ok_log ("");

	source->hr = S_OK;
	ok_hr (IWbemObjectSink_Indicate (sink, 3, objects), S_OK);
	ok_log ("W:3(201) W:3(202) W:3(203)");
	ok_hr (IWbemObjectSink_Indicate (sink, 0, objects), S_OK);
	ok_hr (IWbemObjectSink_Indicate (sink, -1, objects), S_OK);
	ok_log ("");
	source->hr = 0x47707;
	ok_hr (IWbemObjectSink_Indicate (sink, 2, objects), 0x47707);
	ok_log ("W:3(201) W:3(202)");
	source->hr = WBEM_E_CALL_CANCELLED;
	ok_hr (IWbemObjectSink_Indicate (sink, 3, objects), WBEM_E_CALL_CANCELLED);
	ok_log ("W:3(201)");
	ok_hr (IWbemObjectSink_SetStatus (sink, 0x301, 0x302, (BSTR) (ULONG_PTR) 0x303, (IWbemClassObject *) (ULONG_PTR) 0x304), WBEM_E_CALL_CANCELLED);
	ok_log ("W:4(301,302,303,304)");
	source->hr = 0x47708;
	ok_hr (IWbemObjectSink_SetStatus (sink, 0, 0, NULL, NULL), 0x47708);
	ok_log ("W:4(0,0,0,0)");
	IWbemObjectSink_Release (sink);
}

static void
test_stub (void)
{
	static const UINT local_values [] = { 1, 2, 0xff };
	Factory factory = { factory_vtbl, NULL, "Unsecapp" };
	Mock source, apartment, stub_mock;
	IUnknown *stub;
	DWORD cookie;
	int i;

	set_context ("GetDemultiplexedStub: ");
	mock_init (&source, "W", SOURCE_vtbl, &IID_EventSource);
	stub = UNTOUCHED;
	ok_hr (CALL ("GetDemultiplexedStub", 0, 1, V (&stub)), E_FAIL);
	ok_hr (CALL ("GetDemultiplexedStub", 0, 0, V (&stub)), E_FAIL);
	ok_hr (CALL ("GetDemultiplexedStub", V (&source.iface), 1, 0), E_FAIL);
	ok_log ("");
	source.iid = &IID_IStream;
	ok_hr (CALL ("GetDemultiplexedStub", V (&source.iface), 1, V (&stub)), E_NOINTERFACE);
	ok_log ("W:QI(IWmiEventSource)");
	ok (stub == UNTOUCHED && source.ref == 1, "stub %p, %ld references\n", stub, source.ref);
	source.iid = &IID_EventSource;

	for (i = 0; i < (int) ARRAYSIZE (local_values); i++) {
		stub = NULL;
		ok_hr (CALL ("GetDemultiplexedStub", V (&source.iface), local_values [i], V (&stub)), S_OK);
		ok_log ("W:QI(IWmiEventSource)");
		ok (source.ref == 2, "%ld references\n", source.ref);
		if (!stub)
			continue;
		check_sink (stub, &source);
		ok (IUnknown_AddRef (stub) == 2, "wrong count\n");
		ok (IUnknown_Release (stub) == 1, "wrong count\n");
		ok (IUnknown_Release (stub) == 0, "references left\n");
		ok (source.ref == 1, "%ld references\n", source.ref);
	}

	/* Not local: with a fake unsecapp.exe */
	factory.mock = &apartment;
	created_stub = &stub_mock;
	mock_init (&apartment, "A", create_stub_vtbl, &IID_IUnsecuredApartment);
	mock_init (&stub_mock, "K", SINK_vtbl, &IID_IWbemObjectSink);
	ok_hr (CoRegisterClassObject (&CLSID_UnsecuredApartment, (IUnknown *) &factory, CLSCTX_INPROC_SERVER, REGCLS_MULTIPLEUSE, &cookie), S_OK);
	for (i = 0; i < 4; i++) {
		static const char *const logs [] = {
			"W:QI(IWmiEventSource) Unsecapp:Create A:QI(IUnsecuredApartment) A:CreateObjectStub K:QI(IWbemObjectSink)",
			"W:QI(IWmiEventSource) Unsecapp:Create A:QI(IUnsecuredApartment) A:CreateObjectStub",
			"W:QI(IWmiEventSource) Unsecapp:Create A:QI(IUnsecuredApartment)",
			"W:QI(IWmiEventSource) Unsecapp:Create A:QI(IUnsecuredApartment) A:CreateObjectStub K:QI(IWbemObjectSink)",
		};
		static const HRESULT results [] = { S_OK, E_ACCESSDENIED, E_NOINTERFACE, E_NOINTERFACE };

		set_context ("GetDemultiplexedStub remote %d: ", i);
		apartment.hr = i == 1 ? E_ACCESSDENIED : S_OK;
		apartment.iid = i == 2 ? &IID_IStream : &IID_IUnsecuredApartment;
		stub_mock.iid = i == 3 ? &IID_IStream : &IID_IWbemObjectSink;
		stub = UNTOUCHED;
		received_sink = NULL;
		ok_hr (CALL ("GetDemultiplexedStub", V (&source.iface), i == 0 ? 0x100 : 0, V (&stub)), results [i]);
		ok_log (logs [i]);
		ok (stub == (i == 0 ? (void *) &stub_mock.iface : i == 3 ? NULL : UNTOUCHED), "stub %p\n", stub);
		if (i == 0) {
			ok (source.ref == 2, "%ld references\n", source.ref);
			check_sink (received_sink, &source);
			IUnknown_Release (stub);
		}
		if (i == 0 || i == 3)
			ok (IUnknown_Release (received_sink) == 0, "references left to the sink\n");
		ok (source.ref == 1 && apartment.ref == 1 && stub_mock.ref == 1, "references %ld %ld %ld\n", source.ref, apartment.ref, stub_mock.ref);
	}

	/* On a system without unsecapp.exe, the sink itself is the stub */
	if (!is_microsoft) {
		set_context ("GetDemultiplexedStub without unsecapp: ");
		factory.mock = NULL;
		stub = NULL;
		ok_hr (CALL ("GetDemultiplexedStub", V (&source.iface), FALSE, V (&stub)), S_OK);
		ok_log ("W:QI(IWmiEventSource) Unsecapp:Create");
		if (stub) {
			check_sink (stub, &source);
			ok (IUnknown_Release (stub) == 0, "references left\n");
		}
		ok (source.ref == 1, "%ld references\n", source.ref);
	}
	CoRevokeClassObject (cookie);
	log_text [0] = 0;
}

/*
 * SetSecurity and ResetSecurity
 */

static DWORD
handle_count (void)
{
	DWORD count = 0;

	GetProcessHandleCount (GetCurrentProcess (), &count);
	return count;
}

/* Other threads of COM open and close handles too: give them time */
static void
check_handle_count (DWORD expected)
{
	int i;

	for (i = 0; i < 50 && handle_count () != expected; i++)
		Sleep (20);
	ok (handle_count () == expected, "%lu handles, %lu before\n", handle_count (), expected);
}

/* The number of disabled privileges of the token of the thread, or -1 without token */
static int
disabled_privileges (SECURITY_IMPERSONATION_LEVEL *level)
{
	BYTE buffer [4096];
	TOKEN_PRIVILEGES *privileges = (TOKEN_PRIVILEGES *) buffer;
	HANDLE token;
	DWORD size, i;
	int count = 0;

	if (!OpenThreadToken (GetCurrentThread (), TOKEN_QUERY, TRUE, &token))
		return -1;
	privileges->PrivilegeCount = 0;
	GetTokenInformation (token, TokenPrivileges, privileges, sizeof (buffer), &size);
	for (i = 0; i < privileges->PrivilegeCount; i++)
		count += !(privileges->Privileges [i].Attributes & SE_PRIVILEGE_ENABLED);
	if (level)
		GetTokenInformation (token, TokenImpersonationLevel, level, sizeof (*level), &size);
	CloseHandle (token);
	return count;
}

static void
test_security (void)
{
	SECURITY_IMPERSONATION_LEVEL level, current;
	BYTE reset [4];
	HANDLE token, copy;
	DWORD handles, flags;
	int disabled;

	set_context ("SetSecurity: ");
	memset (reset, 0x55, sizeof (reset));
	token = UNTOUCHED;
	ok_hr (CALL ("SetSecurity", 0, V (&token)), E_FAIL);
	ok_hr (CALL ("SetSecurity", V (reset), 0), E_FAIL);
	ok (token == UNTOUCHED && reset [0] == 0x55, "token %p, reset %x\n", token, reset [0]);

	handles = handle_count ();
	ok_hr (CALL ("SetSecurity", V (reset), V (&token)), S_OK);
	ok (reset [0] == 0 && reset [1] == 0x55 && !token, "reset %x %x, token %p\n", reset [0], reset [1], token);
	disabled = disabled_privileges (&current);
	ok (disabled == 0 && current == SecurityImpersonation, "%d disabled privileges, level %d\n", disabled, current);

	/* All are enabled now: there is nothing to do, and that is an error */
	token = UNTOUCHED;
	reset [0] = 0x55;
	ok_hr (CALL ("SetSecurity", V (reset), V (&token)), E_FAIL);
	ok (reset [0] == 0 && !token, "reset %x, token %p\n", reset [0], token);
	ok (disabled_privileges (NULL) == 0, "the token of the thread changed\n");
	ok_hr (CALL ("ResetSecurity", 0), S_OK);
	ok (disabled_privileges (NULL) == -1, "the thread kept its token\n");
	check_handle_count (handles);

	for (level = SecurityIdentification; level <= SecurityDelegation; level++) {
		set_context ("SetSecurity, level %d: ", level);
		if (!ImpersonateSelf (level)) {
			skip ("no token of level %d: error %lu\n", level, GetLastError ());
			continue;
		}
		ok (disabled_privileges (NULL) > 0, "nothing is disabled\n");
		ok_hr (CALL ("SetSecurity", V (reset), V (&token)), S_OK);
		ok (reset [0] == TRUE && token, "reset %x, token %p\n", reset [0], token);
		disabled = disabled_privileges (&current);
		ok (disabled == 0 && current == level, "%d disabled privileges, level %d\n", disabled, current);
		ok_hr (CALL ("ResetSecurity", V (token)), S_OK);
		ok (!GetHandleInformation (token, &flags), "the token is still open\n");
		disabled = disabled_privileges (&current);
		ok (disabled > 0 && current == level, "%d disabled privileges, level %d\n", disabled, current);
		RevertToSelf ();
		check_handle_count (handles);
	}

	set_context ("SetSecurity, anonymous: ");
	ok (ImpersonateSelf (SecurityAnonymous), "ImpersonateSelf error %lu\n", GetLastError ());
	token = UNTOUCHED;
	ok_hr (CALL ("SetSecurity", V (reset), V (&token)), E_FAIL);
	ok (reset [0] == 0 && !token, "reset %x, token %p\n", reset [0], token);
	RevertToSelf ();
	check_handle_count (handles);

	/* The handle is closed, even when the thread cannot take it */
	set_context ("ResetSecurity: ");
	copy = CreateEventW (NULL, FALSE, FALSE, NULL);
	ok_hr (CALL ("ResetSecurity", V (copy)), E_UNEXPECTED);
	ok (!GetHandleInformation (copy, &flags), "the handle is still open\n");
	ok_hr (CALL ("ResetSecurity", 0x1234567), E_UNEXPECTED);
}

/*
 * VerifyClientKey
 */

static void
test_client_key (void)
{
	static const WCHAR transports_path [] = L"SOFTWARE\\Microsoft\\WBEM\\Transports";
	static const WCHAR parent_path [] = L"SOFTWARE\\Microsoft\\WBEM\\Transports\\Decoupled";
	static const WCHAR path [] = L"SOFTWARE\\Microsoft\\WBEM\\Transports\\Decoupled\\Client";
	static const WCHAR expected [] = L"D:(A;;CCDCLCSWRC;;;WD)(A;OICINPIO;KA;;;CO)(A;OICI;KA;;;BA)(A;OICI;KA;;;SY)";
	LONG (WINAPI *verify) (void) = (void *) GetProcAddress (dll, "VerifyClientKey");
	DWORD transports_disposition = 0, parent_disposition = 0, disposition = 0, size;
	BYTE saved [2048], buffer [2048];
	WCHAR *sddl = NULL;
	HKEY transports, parent, key;
	BOOL is_saved;
	LONG error;

	set_context ("VerifyClientKey: ");
	if (!is_elevated ()) {
		error = verify ();
		ok (error == ERROR_ACCESS_DENIED, "error %ld\n", error);
		return;
	}

	error = RegCreateKeyExW (HKEY_LOCAL_MACHINE, transports_path, 0, NULL, REG_OPTION_VOLATILE, KEY_READ, NULL, &transports, &transports_disposition);
	ok (!error, "error %ld of the first key\n", error);
	if (error)
		return;
	RegCloseKey (transports);
	error = RegCreateKeyExW (HKEY_LOCAL_MACHINE, parent_path, 0, NULL, REG_OPTION_VOLATILE, KEY_READ, NULL, &parent, &parent_disposition);
	ok (!error, "error %ld of the parent key\n", error);
	if (error)
		return;
	RegCloseKey (parent);
	error = RegCreateKeyExW (HKEY_LOCAL_MACHINE, path, 0, NULL, REG_OPTION_VOLATILE, KEY_ALL_ACCESS, NULL, &key, &disposition);
	ok (!error, "error %ld of the key\n", error);
	if (error)
		return;
	size = sizeof (saved);
	is_saved = !RegGetKeySecurity (key, DACL_SECURITY_INFORMATION, saved, &size);
	ok (is_saved, "no security\n");

	error = verify ();
	ok (!error, "error %ld\n", error);
	size = sizeof (buffer);
	RegGetKeySecurity (key, DACL_SECURITY_INFORMATION, buffer, &size);
	ConvertSecurityDescriptorToStringSecurityDescriptorW (buffer, SDDL_REVISION_1, DACL_SECURITY_INFORMATION, &sddl, NULL);
	ok (sddl && !wcscmp (sddl, expected), "%ls\n", sddl ? sddl : L"(null)");
	LocalFree (sddl);

	/* Without the parent, it is created too, and stays after a restart */
	if (disposition == REG_CREATED_NEW_KEY && parent_disposition == REG_CREATED_NEW_KEY) {
		RegCloseKey (key);
		RegDeleteKeyW (HKEY_LOCAL_MACHINE, path);
		RegDeleteKeyW (HKEY_LOCAL_MACHINE, parent_path);
		if (transports_disposition == REG_CREATED_NEW_KEY)
			RegDeleteKeyW (HKEY_LOCAL_MACHINE, transports_path);
		error = verify ();
		ok (!error, "error %ld without the keys\n", error);
		error = RegOpenKeyExW (HKEY_LOCAL_MACHINE, path, 0, KEY_ALL_ACCESS, &key);
		ok (!error, "error %ld of the new key\n", error);
		if (!error) {
			HKEY child;

			/* Only possible in a key that is not volatile */
			error = RegCreateKeyExW (key, L"Test", 0, NULL, REG_OPTION_NON_VOLATILE, KEY_READ, NULL, &child, NULL);
			ok (!error, "error %ld of the child key\n", error);
			if (!error) {
				RegCloseKey (child);
				RegDeleteKeyW (key, L"Test");
			}
			RegCloseKey (key);
		}
	} else {
		skip ("the key already exists: its creation is not tested\n");
		if (is_saved)
			RegSetKeySecurity (key, DACL_SECURITY_INFORMATION, saved);
		RegCloseKey (key);
	}
	if (disposition == REG_CREATED_NEW_KEY)
		RegDeleteKeyW (HKEY_LOCAL_MACHINE, path);
	if (parent_disposition == REG_CREATED_NEW_KEY)
		RegDeleteKeyW (HKEY_LOCAL_MACHINE, parent_path);
	if (transports_disposition == REG_CREATED_NEW_KEY)
		RegDeleteKeyW (HKEY_LOCAL_MACHINE, transports_path);
}

/*
 * Several threads
 */

typedef struct { IUnknown *wrapper, *stub; const IID *iid; LONG errors; HANDLE start; } Shared;

static DWORD WINAPI
use_shared_objects (void *arg)
{
	Shared *shared = arg;
	IUnknown *object, *identity;
	IClientSecurity *security;
	int i;

	WaitForSingleObject (shared->start, INFINITE);
	for (i = 0; i < 5000; i++) {
		if (IUnknown_QueryInterface (shared->wrapper, shared->iid, (void **) &object) != S_OK ||
		    IUnknown_QueryInterface (object, &IID_IUnknown, (void **) &identity) != S_OK ||
		    IUnknown_QueryInterface (identity, &IID_IClientSecurity, (void **) &security) != S_OK) {
			InterlockedIncrement (&shared->errors);
			return 1;
		}
		IUnknown_AddRef (shared->wrapper);
		if (IUnknown_Release (object) != 0 || IClientSecurity_Release (security) != 0)
			InterlockedIncrement (&shared->errors);
		IUnknown_Release (identity);
		if (IUnknown_Release (shared->wrapper) == 0)
			InterlockedIncrement (&shared->errors);
		IUnknown_AddRef (shared->stub);
		IWbemObjectSink_SetStatus ((IWbemObjectSink *) shared->stub, 0, 0, NULL, NULL);
		if (IUnknown_Release (shared->stub) == 0)
			InterlockedIncrement (&shared->errors);
	}
	return 0;
}

static void
test_threads (void)
{
	Mock object, result, source;
	HANDLE threads [8];
	Shared shared = { 0 };
	int i;

	set_context ("threads: ");
	init_result_mocks (&result_functions [0], &object, &result);
	mock_init (&source, "W", SOURCE_vtbl, &IID_EventSource);
	ok_hr (call_result_function (&result_functions [0], &object.iface, &shared.wrapper, NULL, NULL), S_OK);
	ok_hr (CALL ("GetDemultiplexedStub", V (&source.iface), 1, V (&shared.stub)), S_OK);
	shared.iid = result.iid;
	shared.start = CreateEventW (NULL, TRUE, FALSE, NULL);
	for (i = 0; i < (int) ARRAYSIZE (threads); i++)
		threads [i] = CreateThread (NULL, 0, use_shared_objects, &shared, 0, NULL);
	SetEvent (shared.start);
	WaitForMultipleObjects (ARRAYSIZE (threads), threads, TRUE, INFINITE);
	for (i = 0; i < (int) ARRAYSIZE (threads); i++)
		CloseHandle (threads [i]);
	CloseHandle (shared.start);
	ok (!shared.errors, "%ld errors\n", shared.errors);
	ok (result.ref == 3 && source.ref == 2, "references %ld %ld\n", result.ref, source.ref);
	ok (IUnknown_Release (shared.wrapper) == 0, "references left\n");
	ok (IUnknown_Release (shared.stub) == 0, "references left\n");
	ok (result.ref == 1 && source.ref == 1, "references %ld %ld\n", result.ref, source.ref);
	log_text [0] = 0;
}

#include "wmi_test.h"

/*
 * Main
 */

static void
test_exports (void)
{
	static const char *const others [] = {
		"WriteQWORD", "WriteSingle", "WriteDouble", "BlessIWbemServices", "BlessIWbemServicesObject", "ConnectServerWmi", "GetErrorInfo", "Initialize",
		"GetDemultiplexedStub", "SetSecurity", "ResetSecurity", "VerifyClientKey",
	};
	int i;

	set_context ("exports: ");
#define CHECK(name) ok (GetProcAddress (dll, name) != NULL, "%s is missing\n", name)
	for (i = 0; i < (int) ARRAYSIZE (object_functions); i++)
		CHECK (object_functions [i].name);
	for (i = 0; i < (int) ARRAYSIZE (qualifier_functions); i++)
		CHECK (qualifier_functions [i].name);
	for (i = 0; i < (int) ARRAYSIZE (threading_functions); i++)
		CHECK (threading_functions [i].name);
	for (i = 0; i < (int) ARRAYSIZE (result_functions); i++)
		CHECK (result_functions [i].name);
	for (i = 0; i < (int) ARRAYSIZE (others); i++)
		CHECK (others [i]);
}

static void
test_fake_objects (void)
{
	int i;

	test_forwarders (object_functions, ARRAYSIZE (object_functions), OBJECT_vtbl, &IID_IWbemObjectAccess);
	test_forwarders (qualifier_functions, ARRAYSIZE (qualifier_functions), QUALIFIERS_vtbl, &IID_IWbemQualifierSet);
	test_forwarders (threading_functions, ARRAYSIZE (threading_functions), THREADING_vtbl, &IID_IComThreadingInfo);
	test_write_values ();
	test_bless ("BlessIWbemServices");
	test_bless ("BlessIWbemServicesObject");
	for (i = 0; i < (int) ARRAYSIZE (result_functions); i++)
		test_result_function (&result_functions [i]);
	test_wrappers ();
	test_connect ();
	test_error_info ();
	test_initialize ();
	test_stub ();
	test_security ();
	test_threads ();
}

/* Say which library this is: a test of the wrong one proves nothing. */
static BOOL
load_library (const WCHAR *path)
{
	WCHAR loaded [MAX_PATH], *company = NULL;
	BYTE version [4096];
	UINT length;

	dll = LoadLibraryExW (path, NULL, LOAD_WITH_ALTERED_SEARCH_PATH);
	if (!dll) {
		printf ("cannot load %ls: error %lu\n", path, GetLastError ());
		return FALSE;
	}
	GetModuleFileNameW (dll, loaded, ARRAYSIZE (loaded));
	if (GetFileVersionInfoW (loaded, 0, sizeof (version), version) && VerQueryValueW (version, L"\\StringFileInfo\\040904B0\\CompanyName", (void **) &company, &length))
		is_microsoft = wcsstr (company, L"Microsoft") != NULL;
	printf ("library: %ls (%s), %d bits, %s\n", loaded, is_microsoft ? ".NET Framework" : "not from Microsoft", (int) sizeof (void *) * 8, is_elevated () ? "elevated" : "not elevated");
	fflush (stdout);
	return TRUE;
}

static DWORD WINAPI
test_apartment (void *arg)
{
	BOOL single_threaded = *(BOOL *) arg;

	ok_hr (CoInitializeEx (NULL, single_threaded ? COINIT_APARTMENTTHREADED : COINIT_MULTITHREADED), S_OK);
	test_fake_objects ();
	test_wmi (single_threaded);
	CoUninitialize ();
	return 0;
}

/* Say which call crashes the library */
static LONG WINAPI
report_crash (EXCEPTION_POINTERS *exception)
{
	HMODULE module = NULL;
	void *address = exception->ExceptionRecord->ExceptionAddress;

	GetModuleHandleExW (GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT, address, &module);
	printf ("%scrash 0x%08lx at %p, %s\n%d tests before\n", context, exception->ExceptionRecord->ExceptionCode, address, module == dll ? "in the library" : "outside of the library", tests);
	fflush (stdout);
	TerminateProcess (GetCurrentProcess (), 3);
	return EXCEPTION_EXECUTE_HANDLER;
}

/* Say which call never returns: no other check waits for more than 30 seconds */
static DWORD WINAPI
report_hang (void *arg)
{
	int before;

	do {
		before = tests;
		Sleep (40000);
	} while (before != tests);
	printf ("%shangs\n%d tests before\n", context, tests);
	TerminateProcess (GetCurrentProcess (), 4);
	return 0;
}

int
wmain (int argc, WCHAR **argv)
{
	int i, rounds = argc > 2 ? _wtoi (argv [2]) : 0;
	HANDLE thread, token;
	DWORD off = 0;

	if (argc < 2) {
		printf ("usage: wminet_test <library> [rounds]\n");
		return 2;
	}
	InitializeCriticalSection (&log_lock);
	/* A 32-bit program without a manifest gets its own copy of the registry */
	if (OpenProcessToken (GetCurrentProcess (), TOKEN_ADJUST_DEFAULT, &token)) {
		SetTokenInformation (token, TokenVirtualizationEnabled, &off, sizeof (off));
		CloseHandle (token);
	}
	setvbuf (stdout, NULL, _IONBF, 0);
	SetUnhandledExceptionFilter (report_crash);
	if (argc < 3)
		CloseHandle (CreateThread (NULL, 0, report_hang, NULL, 0, NULL));
	/* The security belongs to the process, and a thread must keep COM alive */
	ok_hr (CoInitializeEx (NULL, COINIT_MULTITHREADED), S_OK);
	ok_hr (CoInitializeSecurity (NULL, -1, NULL, NULL, RPC_C_AUTHN_LEVEL_DEFAULT, RPC_C_IMP_LEVEL_IMPERSONATE, NULL, EOAC_NONE, NULL), S_OK);
	if (!load_library (argv [1]))
		return 2;

	test_exports ();
	if (rounds) {
		test_leaks (rounds);
	} else {
		for (i = FALSE; i <= TRUE; i++) {
			printf ("%s apartment\n", i ? "single-threaded" : "multithreaded");
			fflush (stdout);
			thread = CreateThread (NULL, 0, test_apartment, &i, 0, NULL);
			WaitForSingleObject (thread, INFINITE);
			CloseHandle (thread);
		}
		test_client_key ();
	}
	CoUninitialize ();
	printf ("%d tests, %d failures, %d skipped\n", tests, failures, skipped);
	return failures != 0;
}
