/*
 * The tests of wminet_test.c that use the WMI of the system
 *
 * Licensed under the MIT license. See LICENSE file in the project root for full license information.
 */

#define TEST_CLASS L"RetiaroWmiTest"

static HRESULT
connect_to (const WCHAR *resource, const WCHAR *user, IWbemServices **services)
{
	*services = NULL;
	return CALL ("ConnectServerWmi", V (text (resource)), V (text (user)), 0, 0, 0, 0, 0, V (services), 3, 6);
}

/* The arguments that the four functions with an enumerator have in common */
#define RESULT_ARGS(out, services) V (out), 6, 3, V (services), 0, 0, 0
#define SEMISYNC (WBEM_FLAG_RETURN_IMMEDIATELY | WBEM_FLAG_FORWARD_ONLY)

static HRESULT
exec_query (IWbemServices *services, const WCHAR *query, LONG flags, IEnumWbemClassObject **enumerator)
{
	*enumerator = NULL;
	return CALL ("ExecQueryWmi", V (text (L"WQL")), V (text (query)), flags, 0, RESULT_ARGS (enumerator, services));
}

static int
count_objects (IEnumWbemClassObject *enumerator)
{
	IWbemClassObject *object;
	ULONG returned;
	int count = 0;

	while (IEnumWbemClassObject_Next (enumerator, 30000, 1, &object, &returned) == S_OK && returned == 1) {
		IWbemClassObject_Release (object);
		count++;
	}
	return count;
}

/* WMI hangs when it ends an event query in a single-threaded apartment on some systems */
static BOOL
skips_events (BOOL single_threaded)
{
	if (!single_threaded || !GetEnvironmentVariableW (L"WMINET_NO_EVENTS_IN_STA", NULL, 0))
		return FALSE;
	skip ("not in this apartment, as asked\n");
	return TRUE;
}

/* Enumerators, on a wrapped IWbemServices */
static void
test_wmi_enumerators (IWbemServices *services, BOOL single_threaded)
{
	IEnumWbemClassObject *enumerator, *copy;
	IWbemClassObject *object;
	IWbemServices *child;
	ULONG returned;
	HRESULT hr;
	int count;

	set_context ("WMI enumerators, query: ");
	ok_hr (exec_query (services, L"SELECT * FROM Win32_OperatingSystem", WBEM_FLAG_RETURN_IMMEDIATELY, &enumerator), S_OK);
	if (enumerator) {
		check_interfaces (enumerator, &IID_IEnumWbemClassObject, TRUE);
		object = NULL;
		hr = IEnumWbemClassObject_Next (enumerator, 30000, 1, &object, &returned);
		ok (hr == S_OK && object, "Next 0x%08lx\n", hr);
		if (object)
			IWbemClassObject_Release (object);
		ok_hr (IEnumWbemClassObject_Reset (enumerator), S_OK);
		copy = NULL;
		ok_hr (CALL ("CloneEnumWbemClassObject", V (&copy), 6, 3, V (enumerator), 0, 0, 0), S_OK);
		if (copy) {
			ok (count_objects (copy) == 1, "wrong number of objects\n");
			ok (IEnumWbemClassObject_Release (copy) == 0, "references left\n");
		}
		if (!is_microsoft) {
			ok_hr (IEnumWbemClassObject_Skip (enumerator, 30000, 1), S_OK);
			hr = IEnumWbemClassObject_Skip (enumerator, 30000, 1);
			ok (hr == S_FALSE, "Skip at the end 0x%08lx\n", hr);
		}
		ok (IEnumWbemClassObject_Release (enumerator) == 0, "references left\n");
	}

	set_context ("WMI enumerators, instances: ");
	enumerator = NULL;
	ok_hr (CALL ("CreateInstanceEnumWmi", V (text (L"Win32_ComputerSystem")), SEMISYNC, 0, RESULT_ARGS (&enumerator, services)), S_OK);
	if (enumerator) {
		ok (count_objects (enumerator) == 1, "wrong number of objects\n");
		IEnumWbemClassObject_Release (enumerator);
	}

	set_context ("WMI enumerators, classes: ");
	enumerator = NULL;
	ok_hr (CALL ("CreateClassEnumWmi", 0, SEMISYNC | WBEM_FLAG_SHALLOW, 0, RESULT_ARGS (&enumerator, services)), S_OK);
	if (enumerator) {
		count = count_objects (enumerator);
		ok (count > 5, "%d classes\n", count);
		IEnumWbemClassObject_Release (enumerator);
	}

	set_context ("WMI enumerators, events: ");
	enumerator = NULL;
	if (!skips_events (single_threaded)) {
		hr = CALL ("ExecNotificationQueryWmi", V (text (L"WQL")), V (text (L"SELECT * FROM __InstanceModificationEvent WITHIN 1 WHERE TargetInstance ISA 'Win32_LocalTime'")), SEMISYNC, 0, RESULT_ARGS (&enumerator, services));
		ok_hr (hr, S_OK);
	}
	if (enumerator) {
		object = NULL;
		hr = IEnumWbemClassObject_Next (enumerator, 30000, 1, &object, &returned);
		ok (hr == S_OK && object, "no event: 0x%08lx\n", hr);
		if (object)
			IWbemClassObject_Release (object);
		IEnumWbemClassObject_Release (enumerator);
	}

	/* The methods of the wrapped object itself */
	set_context ("WMI namespaces: ");
	child = NULL;
	ok_hr (connect_to (L"root", NULL, &child), S_OK);
	if (child) {
		IWbemServices *opened = NULL;

		ok_hr (IWbemServices_OpenNamespace (child, text (L"cimv2"), WBEM_FLAG_RETURN_WBEM_COMPLETE, NULL, &opened, NULL), S_OK);
		if (opened) {
			check_interfaces (opened, &IID_IWbemServices, TRUE);
			IWbemServices_Release (opened);
		}
		IWbemServices_Release (child);
	}
}

static void
test_wmi_errors (IWbemServices *services)
{
	IEnumWbemClassObject *enumerator;
	IWbemClassObject *object, *status;
	IWbemServices *other;
	IErrorInfo *info;
	ULONG returned;
	HRESULT hr;

	set_context ("WMI errors: ");
	ok_hr (connect_to (L"root\\RetiaroMissing", NULL, &other), WBEM_E_INVALID_NAMESPACE);
	ok (!other, "services %p\n", other);
	ok_hr (connect_to (L"root\\cimv2", L"user", &other), WBEM_E_LOCAL_CREDENTIALS);
	ok (!other, "services %p\n", other);

	object = NULL;
	ok_hr (IWbemServices_GetObject (services, text (L"RetiaroMissing"), 0, NULL, &object, NULL), WBEM_E_NOT_FOUND);
	SetErrorInfo (0, NULL);

	hr = exec_query (services, L"SELECT * FROM RetiaroMissing", 0, &enumerator);
	if (SUCCEEDED (hr)) {
		object = NULL;
		hr = IEnumWbemClassObject_Next (enumerator, 30000, 1, &object, &returned);
	}
	ok (hr == (HRESULT) WBEM_E_INVALID_CLASS || hr == (HRESULT) WBEM_E_NOT_FOUND, "query of a missing class 0x%08lx\n", hr);
	if (enumerator)
		IEnumWbemClassObject_Release (enumerator);
	/* The error is a WMI object: System.Management reads its properties */
	info = get_error_info ();
	if (info == NO_ERROR_INFO) {
		skip ("no error object for a missing class\n");
	} else {
		hr = IErrorInfo_QueryInterface (info, &IID_IWbemClassObject, (void **) &status);
		ok (hr == S_OK, "no IWbemClassObject in the error: 0x%08lx\n", hr);
		if (SUCCEEDED (hr)) {
			VARIANT value;

			VariantInit (&value);
			ok_hr (IWbemClassObject_Get (status, L"__CLASS", 0, &value, NULL, NULL), S_OK);
			ok (V_VT (&value) == VT_BSTR && !wcscmp (V_BSTR (&value), L"__ExtendedStatus"), "wrong class\n");
			VariantClear (&value);
			IWbemClassObject_Release (status);
		}
		IErrorInfo_Release (info);
	}

	hr = exec_query (services, L"this is no query", SEMISYNC, &enumerator);
	if (SUCCEEDED (hr))
		hr = IEnumWbemClassObject_Next (enumerator, 30000, 1, &object, &returned);
	ok (hr == (HRESULT) WBEM_E_INVALID_QUERY || hr == (HRESULT) WBEM_E_UNPARSABLE_QUERY, "invalid query 0x%08lx\n", hr);
	if (enumerator)
		IEnumWbemClassObject_Release (enumerator);
	SetErrorInfo (0, NULL);
}

/* A new class, in memory only: all functions of IWbemClassObject and IWbemQualifierSet */
static IWbemClassObject *
create_class (IWbemServices *services)
{
	IWbemClassObject *class_object = NULL, *in = NULL, *out = NULL;
	IWbemQualifierSet *qualifiers;
	SAFEARRAY *names;
	VARIANT value;
	CIMTYPE type;
	LONG flavor, bound;
	BSTR name;
	HRESULT hr;

	set_context ("WMI class: ");
	hr = IWbemServices_GetObject (services, NULL, 0, NULL, &class_object, NULL);
	ok_hr (hr, S_OK);
	if (FAILED (hr) || !class_object)
		return NULL;

	V_VT (&value) = VT_BSTR;
	V_BSTR (&value) = text (TEST_CLASS);
	ok_hr (CALL ("Put", 5, V (class_object), V (L"__CLASS"), 0, V (&value), 0), S_OK);
	V_VT (&value) = VT_NULL;
	ok_hr (CALL ("Put", 5, V (class_object), V (L"Number"), 0, V (&value), CIM_SINT32), S_OK);
	ok_hr (CALL ("Put", 5, V (class_object), V (L"Text"), 0, V (&value), CIM_STRING), S_OK);
	ok_hr (CALL ("Put", 5, V (class_object), V (L"Extra"), 0, V (&value), CIM_UINT8), S_OK);
	ok_hr (CALL ("Delete", 6, V (class_object), V (L"Extra")), S_OK);
	ok_hr (CALL ("Delete", 6, V (class_object), V (L"Extra")), WBEM_E_NOT_FOUND);

	/* The key */
	qualifiers = NULL;
	ok_hr (CALL ("GetPropertyQualifierSet", 11, V (class_object), V (L"Number"), V (&qualifiers)), S_OK);
	if (qualifiers) {
		V_VT (&value) = VT_BOOL;
		V_BOOL (&value) = VARIANT_TRUE;
		ok_hr (CALL ("QualifierSet_Put", 4, V (qualifiers), V (L"key"), V (&value), WBEM_FLAVOR_FLAG_PROPAGATE_TO_INSTANCE | WBEM_FLAVOR_NOT_OVERRIDABLE), S_OK);
		IWbemQualifierSet_Release (qualifiers);
	}

	/* The qualifiers of the class */
	qualifiers = NULL;
	ok_hr (CALL ("GetQualifierSet", 3, V (class_object), V (&qualifiers)), S_OK);
	if (qualifiers) {
		V_VT (&value) = VT_BSTR;
		V_BSTR (&value) = text (L"text");
		ok_hr (CALL ("QualifierSet_Put", 4, V (qualifiers), V (L"Description"), V (&value), WBEM_FLAVOR_FLAG_PROPAGATE_TO_INSTANCE), S_OK);
		VariantInit (&value);
		flavor = -1;
		ok_hr (CALL ("QualifierSet_Get", 3, V (qualifiers), V (L"Description"), 0, V (&value), V (&flavor)), S_OK);
		ok (V_VT (&value) == VT_BSTR && !wcscmp (V_BSTR (&value), L"text"), "wrong value\n");
		ok (flavor == WBEM_FLAVOR_FLAG_PROPAGATE_TO_INSTANCE, "flavor 0x%lx\n", flavor);
		VariantClear (&value);
		names = NULL;
		ok_hr (CALL ("QualifierSet_GetNames", 6, V (qualifiers), 0, V (&names)), S_OK);
		if (names) {
			SafeArrayGetUBound (names, 1, &bound);
			ok (bound == 0, "last name %ld\n", bound);
			SafeArrayDestroy (names);
		}
		ok_hr (CALL ("QualifierSet_BeginEnumeration", 7, V (qualifiers), 0), S_OK);
		name = NULL;
		ok_hr (CALL ("QualifierSet_Next", 8, V (qualifiers), 0, V (&name), 0, 0), S_OK);
		ok (name && !wcscmp (name, L"Description"), "wrong name\n");
		SysFreeString (name);
		ok_hr (CALL ("QualifierSet_Next", 8, V (qualifiers), 0, V (&name), 0, 0), WBEM_S_NO_MORE_DATA);
		ok_hr (CALL ("QualifierSet_EndEnumeration", 9, V (qualifiers)), S_OK);
		ok_hr (CALL ("QualifierSet_Delete", 5, V (qualifiers), V (L"Description")), S_OK);
		ok_hr (CALL ("QualifierSet_Get", 3, V (qualifiers), V (L"Description"), 0, 0, 0), WBEM_E_NOT_FOUND);
		IWbemQualifierSet_Release (qualifiers);
	}

	/* The methods */
	ok_hr (CALL ("PutMethod", 20, V (class_object), V (L"Run"), 0, 0, 0), S_OK);
	ok_hr (CALL ("PutMethod", 20, V (class_object), V (L"Stop"), 0, 0, 0), S_OK);
	ok_hr (CALL ("DeleteMethod", 21, V (class_object), V (L"Stop")), S_OK);
	ok_hr (CALL ("GetMethod", 19, V (class_object), V (L"Run"), 0, V (&in), V (&out)), S_OK);
	ok (!in && !out, "parameters %p %p\n", in, out);
	ok_hr (CALL ("GetMethod", 19, V (class_object), V (L"Stop"), 0, V (&in), V (&out)), WBEM_E_NOT_FOUND);
	qualifiers = NULL;
	ok_hr (CALL ("GetMethodQualifierSet", 25, V (class_object), V (L"Run"), V (&qualifiers)), S_OK);
	if (qualifiers)
		IWbemQualifierSet_Release (qualifiers);
	name = NULL;
	ok_hr (CALL ("GetMethodOrigin", 26, V (class_object), V (L"Run"), V (&name)), S_OK);
	ok (name && !wcscmp (name, TEST_CLASS), "wrong origin\n");
	SysFreeString (name);
	ok_hr (CALL ("BeginMethodEnumeration", 22, V (class_object), 0), S_OK);
	name = NULL;
	ok_hr (CALL ("NextMethod", 23, V (class_object), 0, V (&name), V (&in), V (&out)), S_OK);
	ok (name && !wcscmp (name, L"Run"), "wrong name\n");
	SysFreeString (name);
	ok_hr (CALL ("NextMethod", 23, V (class_object), 0, V (&name), V (&in), V (&out)), WBEM_S_NO_MORE_DATA);
	ok_hr (CALL ("EndMethodEnumeration", 24, V (class_object)), S_OK);

	/* The properties */
	name = NULL;
	ok_hr (CALL ("GetPropertyOrigin", 17, V (class_object), V (L"Text"), V (&name)), S_OK);
	ok (name && !wcscmp (name, TEST_CLASS), "wrong origin\n");
	SysFreeString (name);
	VariantInit (&value);
	type = 0;
	ok_hr (CALL ("Get", 4, V (class_object), V (L"Text"), 0, V (&value), V (&type), V (&flavor)), S_OK);
	ok (V_VT (&value) == VT_NULL && type == CIM_STRING, "variant type %u, type %ld\n", V_VT (&value), type);
	name = NULL;
	ok_hr (CALL ("GetObjectText", 13, V (class_object), 0, V (&name)), S_OK);
	ok (name && wcsstr (name, TEST_CLASS), "wrong text\n");
	SysFreeString (name);
	return class_object;
}

static void
test_wmi_instance (IWbemClassObject *instance)
{
	IWbemClassObject *copy = NULL;
	SAFEARRAY *names = NULL;
	LONG handle = 0, bound, size;
	VARIANT value;
	CIMTYPE type;
	DWORD number = 0;
	BYTE data [32];
	BSTR name;
	HRESULT hr;
	int count;

	set_context ("WMI instance: ");
	V_VT (&value) = VT_I4;
	V_I4 (&value) = 7;
	ok_hr (CALL ("Put", 5, V (instance), V (L"Number"), 0, V (&value), 0), S_OK);
	VariantInit (&value);
	ok_hr (CALL ("Get", 4, V (instance), V (L"Number"), 0, V (&value), 0, 0), S_OK);
	ok (V_VT (&value) == VT_I4 && V_I4 (&value) == 7, "wrong value\n");
	ok_hr (CALL ("InheritsFrom", 18, V (instance), V (L"RetiaroMissing")), S_FALSE);
	ok_hr (CALL ("GetNames", 7, V (instance), 0, WBEM_FLAG_ALWAYS | WBEM_FLAG_NONSYSTEM_ONLY, 0, V (&names)), S_OK);
	if (names) {
		SafeArrayGetUBound (names, 1, &bound);
		ok (bound == 1, "last name %ld\n", bound);
		SafeArrayDestroy (names);
	}
	ok_hr (CALL ("BeginEnumeration", 8, V (instance), WBEM_FLAG_NONSYSTEM_ONLY), S_OK);
	for (count = 0; (hr = CALL ("Next", 9, V (instance), 0, V (&name), 0, 0, 0)) == S_OK; count++)
		SysFreeString (name);
	ok (hr == WBEM_S_NO_MORE_DATA && count == 2, "Next 0x%08lx after %d\n", hr, count);
	ok_hr (CALL ("EndEnumeration", 10, V (instance)), S_OK);
	ok_hr (CALL ("Clone", 12, V (instance), V (&copy)), S_OK);
	if (copy) {
		ok_hr (CALL ("CompareTo", 16, V (instance), 0, V (copy)), WBEM_S_SAME);
		V_VT (&value) = VT_I4;
		V_I4 (&value) = 8;
		CALL ("Put", 5, V (copy), V (L"Number"), 0, V (&value), 0);
		ok_hr (CALL ("CompareTo", 16, V (instance), 0, V (copy)), WBEM_S_DIFFERENT);
		IWbemClassObject_Release (copy);
	}

	/* IWbemObjectAccess has the same address and the same first methods */
	{
		IUnknown *access;

		hr = IWbemClassObject_QueryInterface (instance, &IID_IWbemObjectAccess, (void **) &access);
		if (FAILED (hr)) {
			skip ("the WMI objects have no IWbemObjectAccess\n");
			return;
		}
		ok (access == (IUnknown *) instance, "another address\n");
		IUnknown_Release (access);
	}
	ok_hr (CALL ("Lock", 35, V (instance), 0), S_OK);
	ok_hr (CALL ("GetPropertyHandle", 27, V (instance), V (L"Number"), V (&type), V (&handle)), S_OK);
	ok (type == CIM_SINT32, "type %ld\n", type);
	ok_hr (CALL ("ReadDWORD", 30, V (instance), handle, V (&number)), S_OK);
	ok (number == 7, "number %lu\n", number);
	ok_hr (CALL ("WriteDWORD", 31, V (instance), handle, 9), S_OK);
	name = NULL;
	ok_hr (CALL ("GetPropertyInfoByHandle", 34, V (instance), handle, V (&name), V (&type)), S_OK);
	ok (name && !wcscmp (name, L"Number") && type == CIM_SINT32, "wrong property\n");
	SysFreeString (name);
	size = 0;
	number = 0;
	ok_hr (CALL ("ReadPropertyValue", 29, V (instance), handle, sizeof (number), V (&size), V (&number)), S_OK);
	ok (size == sizeof (number) && number == 9, "size %ld, number %lu\n", size, number);
	ok_hr (CALL ("GetPropertyHandle", 27, V (instance), V (L"Text"), V (&type), V (&handle)), S_OK);
	ok_hr (CALL ("WritePropertyValue", 28, V (instance), handle, sizeof (L"abc"), V (L"abc")), S_OK);
	ok_hr (CALL ("ReadPropertyValue", 29, V (instance), handle, sizeof (data), V (&size), V (data)), S_OK);
	ok (size == sizeof (L"abc") && !memcmp (data, L"abc", sizeof (L"abc")), "size %ld\n", size);
	ok_hr (CALL ("GetPropertyHandle", 27, V (instance), V (L"Missing"), V (&type), V (&handle)), WBEM_E_NOT_FOUND);
	ok_hr (CALL ("Unlock", 36, V (instance), 0), S_OK);
	/* Back to 7 */
	V_VT (&value) = VT_I4;
	V_I4 (&value) = 7;
	CALL ("Put", 5, V (instance), V (L"Number"), 0, V (&value), 0);
}

/* What a call that may have a result object ends with. Releases this object. */
static HRESULT
final_status (HRESULT hr, IWbemCallResult *result)
{
	HRESULT status = -1;

	if (!result)
		return hr;
	ok_hr (hr, S_OK);
	ok_hr (IWbemCallResult_GetCallStatus (result, 30000, &status), S_OK);
	ok (IWbemCallResult_Release (result) == 0, "references left\n");
	return status;
}

static void
test_wmi_objects (IWbemServices *services)
{
	IWbemClassObject *class_object, *derived = NULL, *instance = NULL, *stored = NULL;
	IWbemServices *repository = NULL;
	IWbemCallResult *result = NULL;
	BSTR path = NULL;
	LONG status;
	HRESULT hr;

	class_object = create_class (services);
	if (!class_object)
		return;
	ok_hr (CALL ("SpawnInstance", 15, V (class_object), 0, V (&instance)), S_OK);
	if (instance) {
		test_wmi_instance (instance);
		IWbemClassObject_Release (instance);
		instance = NULL;
	}

	/* The repository */
	set_context ("WMI repository: ");
	if (!is_elevated ()) {
		skip ("only an elevated process can store a class\n");
		IWbemClassObject_Release (class_object);
		return;
	}
	ok_hr (connect_to (L"root\\default", NULL, &repository), S_OK);
	if (!repository) {
		IWbemClassObject_Release (class_object);
		return;
	}
	IWbemServices_DeleteClass (repository, text (TEST_CLASS), 0, NULL, NULL);
	set_context ("WMI repository, new class: ");
	hr = CALL ("PutClassWmi", V (class_object), WBEM_FLAG_CREATE_ONLY | WBEM_FLAG_RETURN_IMMEDIATELY, 0, RESULT_ARGS (&result, repository));
	ok_hr (hr, S_OK);
	if (result) {
		check_interfaces (result, &IID_IWbemCallResult, TRUE);
		status = -1;
		ok_hr (IWbemCallResult_GetCallStatus (result, 30000, &status), S_OK);
		ok (status == S_OK, "status 0x%08lx\n", status);
		ok (IWbemCallResult_Release (result) == 0, "references left\n");
	} else {
		ok (FAILED (hr), "no result\n");
	}
	set_context ("WMI repository, class again: ");
	/* The error is in the result object, or the call returns it when there is none */
	result = NULL;
	hr = CALL ("PutClassWmi", V (class_object), WBEM_FLAG_CREATE_ONLY, 0, RESULT_ARGS (&result, repository));
	ok_hr (final_status (hr, result), WBEM_E_ALREADY_EXISTS);
	/* The library of .NET Framework crashes here */
	if (!is_microsoft)
		ok_hr (CALL ("PutClassWmi", V (class_object), WBEM_FLAG_CREATE_ONLY, 0, 0, 6, 3, V (repository), 0, 0, 0), WBEM_E_ALREADY_EXISTS);
	IWbemClassObject_Release (class_object);

	set_context ("WMI repository, stored class: ");
	hr = IWbemServices_GetObject (repository, text (TEST_CLASS), 0, NULL, &stored, NULL);
	ok_hr (hr, S_OK);
	if (SUCCEEDED (hr) && stored) {
		VARIANT value;

		ok_hr (CALL ("SpawnDerivedClass", 14, V (stored), 0, V (&derived)), S_OK);
		if (derived)
			IWbemClassObject_Release (derived);
		ok_hr (CALL ("SpawnInstance", 15, V (stored), 0, V (&instance)), S_OK);
		if (instance) {
			V_VT (&value) = VT_I4;
			V_I4 (&value) = 7;
			CALL ("Put", 5, V (instance), V (L"Number"), 0, V (&value), 0);
			ok_hr (CALL ("InheritsFrom", 18, V (instance), V (TEST_CLASS)), S_OK);
			set_context ("WMI repository, new instance: ");
			result = NULL;
			ok_hr (CALL ("PutInstanceWmi", V (instance), WBEM_FLAG_RETURN_IMMEDIATELY, 0, RESULT_ARGS (&result, repository)), S_OK);
			if (result) {
				hr = IWbemCallResult_GetResultString (result, 30000, &path);
				ok (hr == S_OK && path && wcsstr (path, L"RetiaroWmiTest.Number=7"), "path 0x%08lx %ls\n", hr, path ? path : L"(null)");
				SysFreeString (path);
				IWbemCallResult_Release (result);
			}
			set_context ("WMI repository, synchronous: ");
			result = NULL;
			hr = CALL ("PutInstanceWmi", V (instance), 0, 0, RESULT_ARGS (&result, repository));
			ok_hr (final_status (hr, result), S_OK);
			IWbemClassObject_Release (instance);
		}
		IWbemClassObject_Release (stored);
	}
	set_context ("WMI repository, deletion: ");
	/* The methods of the wrapper that give a result object */
	result = NULL;
	ok_hr (IWbemServices_DeleteInstance (repository, text (L"RetiaroWmiTest.Number=7"), WBEM_FLAG_RETURN_IMMEDIATELY, NULL, &result), S_OK);
	if (result) {
		status = -1;
		ok_hr (IWbemCallResult_GetCallStatus (result, 30000, &status), S_OK);
		ok (status == S_OK, "status 0x%08lx\n", status);
		IWbemCallResult_Release (result);
	}
	ok_hr (IWbemServices_DeleteClass (repository, text (TEST_CLASS), 0, NULL, NULL), S_OK);
	ok (IWbemServices_Release (repository) == 0, "references left\n");
}

/*
 * Asynchronous calls
 */

typedef struct { const void *vtbl; LONG ref, objects, statuses; HRESULT result, reply; HANDLE done; } Source;

static HRESULT STDMETHODCALLTYPE
source_query_interface (Source *source, REFIID iid, void **object)
{
	*object = NULL;
	if (!IsEqualIID (iid, &IID_IUnknown) && !IsEqualIID (iid, &IID_EventSource))
		return E_NOINTERFACE;
	InterlockedIncrement (&source->ref);
	*object = source;
	return S_OK;
}

static ULONG STDMETHODCALLTYPE
source_add_ref (Source *source)
{
	return InterlockedIncrement (&source->ref);
}

static ULONG STDMETHODCALLTYPE
source_release (Source *source)
{
	LONG ref = InterlockedDecrement (&source->ref);

	if (!ref) {
		CloseHandle (source->done);
		HeapFree (GetProcessHeap (), 0, source);
	}
	return ref;
}

static HRESULT STDMETHODCALLTYPE
source_indicate (Source *source, IWbemClassObject *object)
{
	InterlockedIncrement (&source->objects);
	return source->reply;
}

static HRESULT STDMETHODCALLTYPE
source_set_status (Source *source, LONG flags, HRESULT result, BSTR message, IWbemClassObject *error)
{
	source->result = result;
	InterlockedIncrement (&source->statuses);
	SetEvent (source->done);
	return S_OK;
}

static const void *const source_vtbl [] = { source_query_interface, source_add_ref, source_release, source_indicate, source_set_status };

/* Wait without blocking the calls to a single-threaded apartment */
static BOOL
wait_for (HANDLE event)
{
	DWORD index;

	return CoWaitForMultipleHandles (0, 30000, 1, &event, &index) == S_OK;
}

/* A connection for one asynchronous call: some versions of WMI do not accept a second one */
static IWbemServices *
connect_for_async (void)
{
	IWbemServices *services;

	ok_hr (connect_to (L"root\\cimv2", NULL, &services), S_OK);
	return services;
}

static void
test_wmi_async (BOOL local, BOOL single_threaded)
{
	Source *source = HeapAlloc (GetProcessHeap (), HEAP_ZERO_MEMORY, sizeof (*source));
	IWbemServices *services;
	IWbemObjectSink *sink;
	IUnknown *stub = NULL;
	HRESULT hr;
	int i;

	set_context ("WMI %s sink: ", local ? "local" : "remote");
	source->vtbl = source_vtbl;
	source->ref = 1;
	source->done = CreateEventW (NULL, FALSE, FALSE, NULL);
	ok_hr (CALL ("GetDemultiplexedStub", V (source), local, V (&stub)), S_OK);
	if (!stub) {
		source_release (source);
		return;
	}
	ok_hr (IUnknown_QueryInterface (stub, &IID_IWbemObjectSink, (void **) &sink), S_OK);
	IUnknown_Release (stub);

	set_context ("WMI %s sink, query: ", local ? "local" : "remote");
	if ((services = connect_for_async ())) {
		ok_hr (hr = IWbemServices_ExecQueryAsync (services, text (L"WQL"), text (L"SELECT * FROM Win32_OperatingSystem"), 0, NULL, sink), S_OK);
		if (SUCCEEDED (hr)) {
			ok (wait_for (source->done), "no completion\n");
			ok (source->objects == 1 && source->result == S_OK, "%ld objects, 0x%08lx\n", source->objects, source->result);
		}
		IWbemServices_Release (services);
	}

	set_context ("WMI %s sink, missing class: ", local ? "local" : "remote");
	if ((services = connect_for_async ())) {
		source->objects = 0;
		ResetEvent (source->done);
		/* The error comes from the call or goes to SetStatus */
		hr = IWbemServices_GetObjectAsync (services, text (L"RetiaroMissing"), 0, NULL, sink);
		if (SUCCEEDED (hr)) {
			ok (wait_for (source->done), "no completion\n");
			hr = source->result;
		}
		ok_hr (hr, WBEM_E_NOT_FOUND);
		ok (source->objects == 0, "%ld objects\n", source->objects);
		IWbemServices_Release (services);
	}

	set_context ("WMI %s sink, cancelled events: ", local ? "local" : "remote");
	if (!skips_events (single_threaded) && (services = connect_for_async ())) {
		source->result = S_OK;
		ResetEvent (source->done);
		ok_hr (hr = IWbemServices_ExecNotificationQueryAsync (services, text (L"WQL"), text (L"SELECT * FROM __InstanceCreationEvent WITHIN 60 WHERE TargetInstance ISA 'Win32_LocalTime'"), 0, NULL, sink), S_OK);
		if (SUCCEEDED (hr)) {
			ok_hr (IWbemServices_CancelAsyncCall (services, sink), S_OK);
			ok (wait_for (source->done), "no completion\n");
			ok (source->result == (HRESULT) WBEM_E_CALL_CANCELLED, "status 0x%08lx\n", source->result);
		}
		IWbemServices_Release (services);
	}

	set_context ("WMI %s sink: ", local ? "local" : "remote");
	IWbemObjectSink_Release (sink);
	/* WMI and unsecapp.exe release their references later */
	for (i = 0; i < 100 && source->ref != 1; i++) {
		HANDLE never = source->done;
		DWORD index;

		CoWaitForMultipleHandles (0, 100, 1, &never, &index);
	}
	ok (source->ref == 1, "%ld references\n", source->ref);
	source_release (source);
}

/* The wrappers in another apartment */

typedef struct { IStream *stream; DWORD model; int count; HRESULT hr; } OtherApartment;

static DWORD WINAPI
use_in_other_apartment (void *arg)
{
	OtherApartment *other = arg;
	IEnumWbemClassObject *enumerator;
	IWbemServices *services;

	CoInitializeEx (NULL, other->model);
	other->hr = CoGetInterfaceAndReleaseStream (other->stream, &IID_IWbemServices, (void **) &services);
	if (SUCCEEDED (other->hr)) {
		other->hr = exec_query (services, L"SELECT * FROM Win32_OperatingSystem", SEMISYNC, &enumerator);
		if (SUCCEEDED (other->hr) && enumerator) {
			other->count = count_objects (enumerator);
			IEnumWbemClassObject_Release (enumerator);
		}
		IWbemServices_Release (services);
	}
	CoUninitialize ();
	return 0;
}

static void
test_wmi_apartments (IWbemServices *services, BOOL single_threaded)
{
	OtherApartment *other = HeapAlloc (GetProcessHeap (), HEAP_ZERO_MEMORY, sizeof (*other));
	HANDLE thread;

	set_context ("WMI in another apartment: ");
	other->model = single_threaded ? COINIT_MULTITHREADED : COINIT_APARTMENTTHREADED;
	ok_hr (CoMarshalInterThreadInterfaceInStream (&IID_IWbemServices, (IUnknown *) services, &other->stream), S_OK);
	if (!other->stream) {
		HeapFree (GetProcessHeap (), 0, other);
		return;
	}
	thread = CreateThread (NULL, 0, use_in_other_apartment, other, 0, NULL);
	if (!wait_for (thread)) {
		/* It still uses the memory */
		ok (FALSE, "the thread does not end\n");
		CloseHandle (thread);
		return;
	}
	CloseHandle (thread);
	ok (other->hr == S_OK && other->count == 1, "0x%08lx, %d objects\n", other->hr, other->count);
	HeapFree (GetProcessHeap (), 0, other);
}

static void
test_wmi (BOOL single_threaded)
{
	IComThreadingInfo *threading = NULL;
	APTTYPE type = APTTYPE_CURRENT;
	IWbemServices *services;

	set_context ("WMI: ");
	ok_hr (CoGetObjectContext (&IID_IComThreadingInfo, (void **) &threading), S_OK);
	if (threading) {
		ok_hr (CALL ("GetCurrentApartmentType", 3, V (threading), V (&type)), S_OK);
		ok (single_threaded ? type == APTTYPE_STA || type == APTTYPE_MAINSTA : type == APTTYPE_MTA, "type %d\n", type);
		IComThreadingInfo_Release (threading);
	}

	ok_hr (connect_to (L"root\\cimv2", NULL, &services), S_OK);
	if (!services)
		return;
	check_interfaces (services, &IID_IWbemServices, TRUE);
	test_wmi_enumerators (services, single_threaded);
	test_wmi_errors (services);
	test_wmi_objects (services);
	test_wmi_async (TRUE, single_threaded);
	test_wmi_async (FALSE, single_threaded);
	test_wmi_apartments (services, single_threaded);
	set_context ("WMI: ");
	ok (IWbemServices_Release (services) == 0, "references left\n");
}

/*
 * Leaks: the same calls again and again
 */

static SIZE_T
heap_bytes (void)
{
	PROCESS_HEAP_ENTRY entry = { 0 };
	HANDLE heaps [64];
	SIZE_T total = 0;
	DWORD count, i;

	count = GetProcessHeaps (ARRAYSIZE (heaps), heaps);
	for (i = 0; i < count && i < ARRAYSIZE (heaps); i++) {
		entry.lpData = NULL;
		HeapLock (heaps [i]);
		while (HeapWalk (heaps [i], &entry))
			if (entry.wFlags & PROCESS_HEAP_ENTRY_BUSY)
				total += entry.cbData;
		HeapUnlock (heaps [i]);
	}
	return total;
}

static void
leak_round (BOOL with_wmi)
{
	IEnumWbemClassObject *enumerator;
	IWbemServices *services;
	int i;

	if (with_wmi) {
		ok_hr (connect_to (L"root\\cimv2", NULL, &services), S_OK);
		if (!services)
			return;
		ok_hr (exec_query (services, L"SELECT * FROM Win32_OperatingSystem", SEMISYNC, &enumerator), S_OK);
		if (enumerator) {
			ok (count_objects (enumerator) == 1, "wrong number of objects\n");
			IEnumWbemClassObject_Release (enumerator);
		}
		IWbemServices_Release (services);
		connect_to (L"root\\RetiaroMissing", NULL, &services);
		return;
	}
	test_bless ("BlessIWbemServices");
	for (i = 0; i < (int) ARRAYSIZE (result_functions); i++)
		test_result_function (&result_functions [i]);
	test_wrappers ();
	test_connect ();
	test_error_info ();
	test_initialize ();
	test_stub ();
	test_security ();
}

static void
test_leaks (int rounds)
{
	DWORD handles;
	SIZE_T bytes;
	int with_wmi, i;

	for (with_wmi = 0; with_wmi < 2; with_wmi++) {
		int count = with_wmi ? rounds / 10 + 1 : rounds;

		for (i = 0; i < count / 4 + 1; i++)
			leak_round (with_wmi);
		handles = handle_count ();
		bytes = heap_bytes ();
		for (i = 0; i < count; i++)
			leak_round (with_wmi);
		set_context ("leaks: ");
		printf ("%d rounds %s WMI: %+ld handles, %+ld heap bytes\n", count, with_wmi ? "with" : "without", (long) (handle_count () - handles), (long) (heap_bytes () - bytes));
		ok ((long) (handle_count () - handles) < count / 4 + 5, "handles leak\n");
		/* The smallest object of the library has 12 bytes, and every round creates many */
		ok ((long) (heap_bytes () - bytes) < count * 4 + 1024, "memory leaks\n");
	}
}
