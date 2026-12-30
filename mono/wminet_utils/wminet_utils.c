/**
 * \file
 * wminet_utils.dll: the native half of System.Management.
 *
 * System.Management (here and in .NET) loads this library and refuses to work
 * when one of the functions that it needs is missing. They are described in the
 * "WMI and Performance Counters" part of the unmanaged API reference of
 * .NET Framework. What the reference does not say was measured with the tests
 * of this directory on Windows 11, with the library of .NET Framework 4.8.1.
 *
 * Licensed under the MIT license. See LICENSE file in the project root for full license information.
 */

#define COBJMACROS
#define CINTERFACE
#include <windows.h>
#include <objbase.h>
#include <oleauto.h>
#include <sddl.h>
#include <wbemidl.h>

/* Implemented by the sinks of System.Management */
static const IID iid_wmi_event_source = { 0x87a5ad68, 0xa38a, 0x43ef, { 0xac, 0xa9, 0xef, 0xe9, 0x10, 0xe5, 0xd2, 0x4c } };

typedef struct WmiEventSource WmiEventSource;

typedef struct {
	HRESULT (STDMETHODCALLTYPE *QueryInterface) (WmiEventSource *source, REFIID iid, void **object);
	ULONG (STDMETHODCALLTYPE *AddRef) (WmiEventSource *source);
	ULONG (STDMETHODCALLTYPE *Release) (WmiEventSource *source);
	HRESULT (STDMETHODCALLTYPE *Indicate) (WmiEventSource *source, IWbemClassObject *object);
	HRESULT (STDMETHODCALLTYPE *SetStatus) (WmiEventSource *source, LONG flags, HRESULT result, BSTR message, IWbemClassObject *error);
} WmiEventSourceVtbl;

struct WmiEventSource {
	const WmiEventSourceVtbl *lpVtbl;
};

static BOOL
is_empty (const WCHAR *string)
{
	return string == NULL || string [0] == 0;
}

/*
 * Wrappers
 *
 * The objects of WMI are proxies: each new interface that .NET asks for is a
 * call to the server, and has the default security of the process instead of
 * the one that the program asked for. So .NET gets a wrapper that only knows
 * IUnknown, IClientSecurity and the interface that it was made for. It answers
 * for the others without asking the inner object.
 *
 * A wrapper is an Identity, which is its IUnknown, and one Facet for each
 * interface pointer that was given. A facet starts with an interface pointer
 * whose methods call the same method of the inner interface.
 */

typedef struct {
	IUnknown IUnknown_iface;
	LONG ref;
	IUnknown *inner;
	const IID *iid;			/* the only interface besides IClientSecurity */
	const void *vtbl;		/* its methods */
} Identity;

typedef struct {
	const void *vtbl;		/* must be first: this is the interface */
	LONG ref;
	IUnknown *inner;		/* the inner interface with the same methods */
	Identity *identity;
} Facet;

static IWbemServicesVtbl services_vtbl;
static IWbemCallResultVtbl call_result_vtbl;
static IWbemObjectSinkVtbl object_sink_vtbl;
static IClientSecurityVtbl security_vtbl;

static void
facet_init (Facet *facet, Identity *identity, const void *vtbl, IUnknown *inner)
{
	facet->vtbl = vtbl;
	facet->ref = 1;
	facet->inner = inner;
	facet->identity = identity;
	IUnknown_AddRef (&identity->IUnknown_iface);
}

static HRESULT STDMETHODCALLTYPE
identity_query_interface (IUnknown *iface, REFIID iid, void **object)
{
	Identity *identity = (Identity *) iface;
	const void *vtbl;
	IUnknown *inner;
	Facet *facet;
	HRESULT hr;

	if (!object)
		return E_POINTER;
	*object = NULL;

	if (IsEqualIID (iid, &IID_IUnknown)) {
		IUnknown_AddRef (iface);
		*object = iface;
		return S_OK;
	}

	if (IsEqualIID (iid, identity->iid))
		vtbl = identity->vtbl;
	else if (IsEqualIID (iid, &IID_IClientSecurity) && identity->iid != &IID_IErrorInfo)
		vtbl = &security_vtbl;
	else
		return E_NOINTERFACE;

	hr = IUnknown_QueryInterface (identity->inner, iid, (void **) &inner);
	if (FAILED (hr))
		return hr;

	facet = (Facet *) CoTaskMemAlloc (sizeof (*facet));
	if (!facet) {
		IUnknown_Release (inner);
		return E_OUTOFMEMORY;
	}
	facet_init (facet, identity, vtbl, inner);
	*object = facet;
	return S_OK;
}

static ULONG STDMETHODCALLTYPE
identity_add_ref (IUnknown *iface)
{
	return InterlockedIncrement (&((Identity *) iface)->ref);
}

static ULONG STDMETHODCALLTYPE
identity_release (IUnknown *iface)
{
	Identity *identity = (Identity *) iface;
	ULONG ref = InterlockedDecrement (&identity->ref);

	if (ref == 0) {
		IUnknown_Release (identity->inner);
		CoTaskMemFree (identity);
	}
	return ref;
}

static IUnknownVtbl identity_vtbl = {
	identity_query_interface,
	identity_add_ref,
	identity_release
};

static HRESULT
facet_query_interface (void *iface, REFIID iid, void **object)
{
	return identity_query_interface (&((Facet *) iface)->identity->IUnknown_iface, iid, object);
}

static ULONG
facet_add_ref (void *iface)
{
	return InterlockedIncrement (&((Facet *) iface)->ref);
}

static ULONG
facet_release (void *iface)
{
	Facet *facet = (Facet *) iface;
	ULONG ref = InterlockedDecrement (&facet->ref);

	if (ref == 0) {
		IUnknown_Release (facet->inner);
		IUnknown_Release (&facet->identity->IUnknown_iface);
		CoTaskMemFree (facet);
	}
	return ref;
}

#define INNER(type, iface) ((type *) ((Facet *) (iface))->inner)

/* The IUnknown methods of a facet, with the types of its interface */
#define FACET_UNKNOWN(prefix, type) \
	static HRESULT STDMETHODCALLTYPE prefix ## _query_interface (type *iface, REFIID iid, void **object) \
	{ return facet_query_interface (iface, iid, object); } \
	static ULONG STDMETHODCALLTYPE prefix ## _add_ref (type *iface) \
	{ return facet_add_ref (iface); } \
	static ULONG STDMETHODCALLTYPE prefix ## _release (type *iface) \
	{ return facet_release (iface); }

/* Set by Initialize */
static LONG give_inner_objects;

/*
 * Replace an object that the caller owns by a wrapper of it. On failure, the
 * object is released and *object is NULL.
 */
static HRESULT
wrap_object (IUnknown **object, const IID *iid, const void *vtbl)
{
	Identity *identity;
	Facet *facet;

	if (give_inner_objects || !*object)
		return S_OK;

	identity = (Identity *) CoTaskMemAlloc (sizeof (*identity));
	facet = (Facet *) CoTaskMemAlloc (sizeof (*facet));
	if (!identity || !facet) {
		CoTaskMemFree (identity);
		CoTaskMemFree (facet);
		IUnknown_Release (*object);
		*object = NULL;
		return E_OUTOFMEMORY;
	}

	identity->IUnknown_iface.lpVtbl = &identity_vtbl;
	identity->ref = 1;
	identity->inner = *object;
	identity->iid = iid;
	identity->vtbl = vtbl;
	IUnknown_AddRef (*object);
	facet_init (facet, identity, vtbl, *object);
	IUnknown_Release (&identity->IUnknown_iface);
	*object = (IUnknown *) facet;
	return S_OK;
}

/* IWbemServices */

FACET_UNKNOWN (services, IWbemServices)

/*
 * The objects that a method gives are wrapped too, even when it fails, except
 * those that System.Management asks through this library: it wraps them itself.
 */
static HRESULT
give_wrapped (HRESULT call_result, IUnknown *object, void *result, const IID *iid, const void *vtbl)
{
	HRESULT hr = wrap_object (&object, iid, vtbl);

	*(void **) result = object;
	return FAILED (hr) && SUCCEEDED (call_result) ? hr : call_result;
}

static HRESULT STDMETHODCALLTYPE
services_open_namespace (IWbemServices *iface, const BSTR name, LONG flags, IWbemContext *context, IWbemServices **services, IWbemCallResult **result)
{
	IWbemServices *inner_services = NULL;
	IWbemCallResult *inner_result = NULL;
	HRESULT hr;

	hr = IWbemServices_OpenNamespace (INNER (IWbemServices, iface), name, flags, context, services ? &inner_services : NULL, result ? &inner_result : NULL);
	if (services)
		hr = give_wrapped (hr, (IUnknown *) inner_services, services, &IID_IWbemServices, &services_vtbl);
	if (result)
		hr = give_wrapped (hr, (IUnknown *) inner_result, result, &IID_IWbemCallResult, &call_result_vtbl);
	return hr;
}

static HRESULT STDMETHODCALLTYPE
services_cancel_async_call (IWbemServices *iface, IWbemObjectSink *sink)
{
	return IWbemServices_CancelAsyncCall (INNER (IWbemServices, iface), sink);
}

static HRESULT STDMETHODCALLTYPE
services_query_object_sink (IWbemServices *iface, LONG flags, IWbemObjectSink **sink)
{
	IWbemObjectSink *inner_sink = NULL;
	HRESULT hr;

	hr = IWbemServices_QueryObjectSink (INNER (IWbemServices, iface), flags, sink ? &inner_sink : NULL);
	return sink ? give_wrapped (hr, (IUnknown *) inner_sink, sink, &IID_IWbemObjectSink, &object_sink_vtbl) : hr;
}

static HRESULT STDMETHODCALLTYPE
services_get_object (IWbemServices *iface, const BSTR path, LONG flags, IWbemContext *context, IWbemClassObject **object, IWbemCallResult **result)
{
	IWbemCallResult *inner_result = NULL;
	HRESULT hr;

	hr = IWbemServices_GetObject (INNER (IWbemServices, iface), path, flags, context, object, result ? &inner_result : NULL);
	return result ? give_wrapped (hr, (IUnknown *) inner_result, result, &IID_IWbemCallResult, &call_result_vtbl) : hr;
}

static HRESULT STDMETHODCALLTYPE
services_get_object_async (IWbemServices *iface, const BSTR path, LONG flags, IWbemContext *context, IWbemObjectSink *sink)
{
	return IWbemServices_GetObjectAsync (INNER (IWbemServices, iface), path, flags, context, sink);
}

static HRESULT STDMETHODCALLTYPE
services_put_class (IWbemServices *iface, IWbemClassObject *object, LONG flags, IWbemContext *context, IWbemCallResult **result)
{
	return IWbemServices_PutClass (INNER (IWbemServices, iface), object, flags, context, result);
}

static HRESULT STDMETHODCALLTYPE
services_put_class_async (IWbemServices *iface, IWbemClassObject *object, LONG flags, IWbemContext *context, IWbemObjectSink *sink)
{
	return IWbemServices_PutClassAsync (INNER (IWbemServices, iface), object, flags, context, sink);
}

static HRESULT STDMETHODCALLTYPE
services_delete_class (IWbemServices *iface, const BSTR name, LONG flags, IWbemContext *context, IWbemCallResult **result)
{
	IWbemCallResult *inner_result = NULL;
	HRESULT hr;

	hr = IWbemServices_DeleteClass (INNER (IWbemServices, iface), name, flags, context, result ? &inner_result : NULL);
	return result ? give_wrapped (hr, (IUnknown *) inner_result, result, &IID_IWbemCallResult, &call_result_vtbl) : hr;
}

static HRESULT STDMETHODCALLTYPE
services_delete_class_async (IWbemServices *iface, const BSTR name, LONG flags, IWbemContext *context, IWbemObjectSink *sink)
{
	return IWbemServices_DeleteClassAsync (INNER (IWbemServices, iface), name, flags, context, sink);
}

static HRESULT STDMETHODCALLTYPE
services_create_class_enum (IWbemServices *iface, const BSTR superclass, LONG flags, IWbemContext *context, IEnumWbemClassObject **enumerator)
{
	return IWbemServices_CreateClassEnum (INNER (IWbemServices, iface), superclass, flags, context, enumerator);
}

static HRESULT STDMETHODCALLTYPE
services_create_class_enum_async (IWbemServices *iface, const BSTR superclass, LONG flags, IWbemContext *context, IWbemObjectSink *sink)
{
	return IWbemServices_CreateClassEnumAsync (INNER (IWbemServices, iface), superclass, flags, context, sink);
}

static HRESULT STDMETHODCALLTYPE
services_put_instance (IWbemServices *iface, IWbemClassObject *instance, LONG flags, IWbemContext *context, IWbemCallResult **result)
{
	return IWbemServices_PutInstance (INNER (IWbemServices, iface), instance, flags, context, result);
}

static HRESULT STDMETHODCALLTYPE
services_put_instance_async (IWbemServices *iface, IWbemClassObject *instance, LONG flags, IWbemContext *context, IWbemObjectSink *sink)
{
	return IWbemServices_PutInstanceAsync (INNER (IWbemServices, iface), instance, flags, context, sink);
}

static HRESULT STDMETHODCALLTYPE
services_delete_instance (IWbemServices *iface, const BSTR path, LONG flags, IWbemContext *context, IWbemCallResult **result)
{
	IWbemCallResult *inner_result = NULL;
	HRESULT hr;

	hr = IWbemServices_DeleteInstance (INNER (IWbemServices, iface), path, flags, context, result ? &inner_result : NULL);
	return result ? give_wrapped (hr, (IUnknown *) inner_result, result, &IID_IWbemCallResult, &call_result_vtbl) : hr;
}

static HRESULT STDMETHODCALLTYPE
services_delete_instance_async (IWbemServices *iface, const BSTR path, LONG flags, IWbemContext *context, IWbemObjectSink *sink)
{
	return IWbemServices_DeleteInstanceAsync (INNER (IWbemServices, iface), path, flags, context, sink);
}

static HRESULT STDMETHODCALLTYPE
services_create_instance_enum (IWbemServices *iface, const BSTR filter, LONG flags, IWbemContext *context, IEnumWbemClassObject **enumerator)
{
	return IWbemServices_CreateInstanceEnum (INNER (IWbemServices, iface), filter, flags, context, enumerator);
}

static HRESULT STDMETHODCALLTYPE
services_create_instance_enum_async (IWbemServices *iface, const BSTR filter, LONG flags, IWbemContext *context, IWbemObjectSink *sink)
{
	return IWbemServices_CreateInstanceEnumAsync (INNER (IWbemServices, iface), filter, flags, context, sink);
}

static HRESULT STDMETHODCALLTYPE
services_exec_query (IWbemServices *iface, const BSTR language, const BSTR query, LONG flags, IWbemContext *context, IEnumWbemClassObject **enumerator)
{
	return IWbemServices_ExecQuery (INNER (IWbemServices, iface), language, query, flags, context, enumerator);
}

static HRESULT STDMETHODCALLTYPE
services_exec_query_async (IWbemServices *iface, const BSTR language, const BSTR query, LONG flags, IWbemContext *context, IWbemObjectSink *sink)
{
	return IWbemServices_ExecQueryAsync (INNER (IWbemServices, iface), language, query, flags, context, sink);
}

static HRESULT STDMETHODCALLTYPE
services_exec_notification_query (IWbemServices *iface, const BSTR language, const BSTR query, LONG flags, IWbemContext *context, IEnumWbemClassObject **enumerator)
{
	return IWbemServices_ExecNotificationQuery (INNER (IWbemServices, iface), language, query, flags, context, enumerator);
}

static HRESULT STDMETHODCALLTYPE
services_exec_notification_query_async (IWbemServices *iface, const BSTR language, const BSTR query, LONG flags, IWbemContext *context, IWbemObjectSink *sink)
{
	return IWbemServices_ExecNotificationQueryAsync (INNER (IWbemServices, iface), language, query, flags, context, sink);
}

static HRESULT STDMETHODCALLTYPE
services_exec_method (IWbemServices *iface, const BSTR path, const BSTR method, LONG flags, IWbemContext *context, IWbemClassObject *in_params, IWbemClassObject **out_params, IWbemCallResult **result)
{
	IWbemCallResult *inner_result = NULL;
	HRESULT hr;

	hr = IWbemServices_ExecMethod (INNER (IWbemServices, iface), path, method, flags, context, in_params, out_params, result ? &inner_result : NULL);
	return result ? give_wrapped (hr, (IUnknown *) inner_result, result, &IID_IWbemCallResult, &call_result_vtbl) : hr;
}

static HRESULT STDMETHODCALLTYPE
services_exec_method_async (IWbemServices *iface, const BSTR path, const BSTR method, LONG flags, IWbemContext *context, IWbemClassObject *in_params, IWbemObjectSink *sink)
{
	return IWbemServices_ExecMethodAsync (INNER (IWbemServices, iface), path, method, flags, context, in_params, sink);
}

static IWbemServicesVtbl services_vtbl = {
	services_query_interface,
	services_add_ref,
	services_release,
	services_open_namespace,
	services_cancel_async_call,
	services_query_object_sink,
	services_get_object,
	services_get_object_async,
	services_put_class,
	services_put_class_async,
	services_delete_class,
	services_delete_class_async,
	services_create_class_enum,
	services_create_class_enum_async,
	services_put_instance,
	services_put_instance_async,
	services_delete_instance,
	services_delete_instance_async,
	services_create_instance_enum,
	services_create_instance_enum_async,
	services_exec_query,
	services_exec_query_async,
	services_exec_notification_query,
	services_exec_notification_query_async,
	services_exec_method,
	services_exec_method_async
};

/* IEnumWbemClassObject */

FACET_UNKNOWN (enumerator, IEnumWbemClassObject)

static HRESULT STDMETHODCALLTYPE
enumerator_reset (IEnumWbemClassObject *iface)
{
	return IEnumWbemClassObject_Reset (INNER (IEnumWbemClassObject, iface));
}

static HRESULT STDMETHODCALLTYPE
enumerator_next (IEnumWbemClassObject *iface, LONG timeout, ULONG count, IWbemClassObject **objects, ULONG *returned)
{
	return IEnumWbemClassObject_Next (INNER (IEnumWbemClassObject, iface), timeout, count, objects, returned);
}

static HRESULT STDMETHODCALLTYPE
enumerator_next_async (IEnumWbemClassObject *iface, ULONG count, IWbemObjectSink *sink)
{
	return IEnumWbemClassObject_NextAsync (INNER (IEnumWbemClassObject, iface), count, sink);
}

static HRESULT STDMETHODCALLTYPE
enumerator_clone (IEnumWbemClassObject *iface, IEnumWbemClassObject **copy)
{
	return IEnumWbemClassObject_Clone (INNER (IEnumWbemClassObject, iface), copy);
}

static HRESULT STDMETHODCALLTYPE
enumerator_skip (IEnumWbemClassObject *iface, LONG timeout, ULONG count)
{
	return IEnumWbemClassObject_Skip (INNER (IEnumWbemClassObject, iface), timeout, count);
}

static IEnumWbemClassObjectVtbl enumerator_vtbl = {
	enumerator_query_interface,
	enumerator_add_ref,
	enumerator_release,
	enumerator_reset,
	enumerator_next,
	enumerator_next_async,
	enumerator_clone,
	enumerator_skip
};

/* IWbemCallResult */

FACET_UNKNOWN (call_result, IWbemCallResult)

static HRESULT STDMETHODCALLTYPE
call_result_get_object (IWbemCallResult *iface, LONG timeout, IWbemClassObject **object)
{
	return IWbemCallResult_GetResultObject (INNER (IWbemCallResult, iface), timeout, object);
}

static HRESULT STDMETHODCALLTYPE
call_result_get_string (IWbemCallResult *iface, LONG timeout, BSTR *string)
{
	return IWbemCallResult_GetResultString (INNER (IWbemCallResult, iface), timeout, string);
}

static HRESULT STDMETHODCALLTYPE
call_result_get_services (IWbemCallResult *iface, LONG timeout, IWbemServices **services)
{
	IWbemServices *inner_services = NULL;
	HRESULT hr;

	hr = IWbemCallResult_GetResultServices (INNER (IWbemCallResult, iface), timeout, services ? &inner_services : NULL);
	return services ? give_wrapped (hr, (IUnknown *) inner_services, services, &IID_IWbemServices, &services_vtbl) : hr;
}

static HRESULT STDMETHODCALLTYPE
call_result_get_status (IWbemCallResult *iface, LONG timeout, LONG *status)
{
	return IWbemCallResult_GetCallStatus (INNER (IWbemCallResult, iface), timeout, status);
}

static IWbemCallResultVtbl call_result_vtbl = {
	call_result_query_interface,
	call_result_add_ref,
	call_result_release,
	call_result_get_object,
	call_result_get_string,
	call_result_get_services,
	call_result_get_status
};

/* IErrorInfo */

FACET_UNKNOWN (error_info, IErrorInfo)

static HRESULT STDMETHODCALLTYPE
error_info_get_guid (IErrorInfo *iface, GUID *guid)
{
	return IErrorInfo_GetGUID (INNER (IErrorInfo, iface), guid);
}

static HRESULT STDMETHODCALLTYPE
error_info_get_source (IErrorInfo *iface, BSTR *source)
{
	return IErrorInfo_GetSource (INNER (IErrorInfo, iface), source);
}

static HRESULT STDMETHODCALLTYPE
error_info_get_description (IErrorInfo *iface, BSTR *description)
{
	return IErrorInfo_GetDescription (INNER (IErrorInfo, iface), description);
}

static HRESULT STDMETHODCALLTYPE
error_info_get_help_file (IErrorInfo *iface, BSTR *file)
{
	return IErrorInfo_GetHelpFile (INNER (IErrorInfo, iface), file);
}

static HRESULT STDMETHODCALLTYPE
error_info_get_help_context (IErrorInfo *iface, DWORD *context)
{
	return IErrorInfo_GetHelpContext (INNER (IErrorInfo, iface), context);
}

static IErrorInfoVtbl error_info_vtbl = {
	error_info_query_interface,
	error_info_add_ref,
	error_info_release,
	error_info_get_guid,
	error_info_get_source,
	error_info_get_description,
	error_info_get_help_file,
	error_info_get_help_context
};

/*
 * IClientSecurity: the proxy argument is the wrapper, and the inner object gets
 * it as it is. A proxy refuses it, as with the library of .NET Framework.
 */

FACET_UNKNOWN (security, IClientSecurity)

static HRESULT STDMETHODCALLTYPE
security_query_blanket (IClientSecurity *iface, IUnknown *proxy, DWORD *service, DWORD *authorization, OLECHAR **principal, DWORD *authn_level, DWORD *imp_level, void **identity, DWORD *capabilities)
{
	return IClientSecurity_QueryBlanket (INNER (IClientSecurity, iface), proxy, service, authorization, principal, authn_level, imp_level, identity, capabilities);
}

static HRESULT STDMETHODCALLTYPE
security_set_blanket (IClientSecurity *iface, IUnknown *proxy, DWORD service, DWORD authorization, OLECHAR *principal, DWORD authn_level, DWORD imp_level, void *identity, DWORD capabilities)
{
	return IClientSecurity_SetBlanket (INNER (IClientSecurity, iface), proxy, service, authorization, principal, authn_level, imp_level, identity, capabilities);
}

static HRESULT STDMETHODCALLTYPE
security_copy_proxy (IClientSecurity *iface, IUnknown *proxy, IUnknown **copy)
{
	return IClientSecurity_CopyProxy (INNER (IClientSecurity, iface), proxy, copy);
}

static IClientSecurityVtbl security_vtbl = {
	security_query_interface,
	security_add_ref,
	security_release,
	security_query_blanket,
	security_set_blanket,
	security_copy_proxy
};

/* IWbemObjectSink, of QueryObjectSink */

FACET_UNKNOWN (object_sink, IWbemObjectSink)

static HRESULT STDMETHODCALLTYPE
object_sink_indicate (IWbemObjectSink *iface, LONG count, IWbemClassObject **objects)
{
	return IWbemObjectSink_Indicate (INNER (IWbemObjectSink, iface), count, objects);
}

static HRESULT STDMETHODCALLTYPE
object_sink_set_status (IWbemObjectSink *iface, LONG flags, HRESULT result, BSTR message, IWbemClassObject *error)
{
	return IWbemObjectSink_SetStatus (INNER (IWbemObjectSink, iface), flags, result, message, error);
}

static IWbemObjectSinkVtbl object_sink_vtbl = {
	object_sink_query_interface,
	object_sink_add_ref,
	object_sink_release,
	object_sink_indicate,
	object_sink_set_status
};

/*
 * Proxy security
 */

/*
 * What Windows gives to CoSetProxyBlanket was measured with objects that log
 * the calls of IClientSecurity. The calls are made on that interface, as
 * CoSetProxyBlanket does. Returns FALSE when the object does not have it.
 */
static BOOL
set_blanket (IUnknown *proxy, DWORD service, DWORD authorization, OLECHAR *principal, DWORD authn_level, DWORD imp_level, COAUTHIDENTITY *identity, DWORD capabilities, HRESULT *result)
{
	IClientSecurity *security;

	if (FAILED (IUnknown_QueryInterface (proxy, &IID_IClientSecurity, (void **) &security)))
		return FALSE;
	*result = IClientSecurity_SetBlanket (security, proxy, service, authorization, principal, authn_level, imp_level, identity, capabilities);
	IClientSecurity_Release (security);
	return TRUE;
}

/* Replaces a value only when the object can give it. */
static void
query_blanket (IUnknown *object, DWORD *service, DWORD *authorization, DWORD *authn_level)
{
	DWORD current_service, current_authorization, current_level, imp_level, capabilities;
	IClientSecurity *security;
	OLECHAR *principal = NULL;
	void *identity;

	if (FAILED (IUnknown_QueryInterface (object, &IID_IClientSecurity, (void **) &security)))
		return;
	if (SUCCEEDED (IClientSecurity_QueryBlanket (security, object, &current_service, &current_authorization, &principal, &current_level, &imp_level, &identity, &capabilities))) {
		*service = current_service;
		*authorization = current_authorization;
		*authn_level = current_level;
		CoTaskMemFree (principal);
	}
	IClientSecurity_Release (security);
}

static HRESULT
secure_proxy (IUnknown *object, const WCHAR *user, const WCHAR *password, const WCHAR *authority, DWORD imp_level, DWORD authn_level)
{
	static const WCHAR ntlm_prefix [] = L"NTLMDOMAIN:", kerberos_prefix [] = L"KERBEROS:";
	DWORD service = RPC_C_AUTHN_DEFAULT, authorization = RPC_C_AUTHZ_NONE, current_level = RPC_C_AUTHN_LEVEL_CONNECT;
	OLECHAR *principal = COLE_DEFAULT_PRINCIPAL;
	const WCHAR *domain = NULL, *separator;
	SIZE_T domain_length = 0;
	COAUTHIDENTITY identity;
	BOOL explicit_security = !is_empty (user) || !is_empty (authority);
	IUnknown *unknown;
	HRESULT hr, unknown_hr;

	/* AuthenticationLevel.Unchanged, or the security of the current user */
	if (authn_level == (DWORD) -1 || !explicit_security)
		query_blanket (object, &service, &authorization, &current_level);
	if (authn_level == (DWORD) -1)
		authn_level = current_level;

	if (!is_empty (authority)) {
		if (_wcsnicmp (authority, ntlm_prefix, ARRAYSIZE (ntlm_prefix) - 1) == 0) {
			domain = authority + ARRAYSIZE (ntlm_prefix) - 1;
			domain_length = wcslen (domain);
			if (domain_length == 0)
				domain = NULL;
		} else if (_wcsnicmp (authority, kerberos_prefix, ARRAYSIZE (kerberos_prefix) - 1) == 0) {
			principal = (OLECHAR *) authority + ARRAYSIZE (kerberos_prefix) - 1;
		} else {
			return E_INVALIDARG;
		}
	}

	if (!is_empty (user)) {
		separator = wcschr (user, L'\\');
		if (separator) {
			/* The domain can only be given once. */
			if (domain)
				return E_INVALIDARG;
			domain = user;
			domain_length = separator - user;
			user = separator + 1;
		}
		ZeroMemory (&identity, sizeof (identity));
		if (user [0]) {
			identity.User = (USHORT *) user;
			identity.UserLength = (ULONG) wcslen (user);
		}
		if (domain) {
			identity.Domain = (USHORT *) domain;
			identity.DomainLength = (ULONG) domain_length;
		}
		if (password) {
			identity.Password = (USHORT *) password;
			identity.PasswordLength = (ULONG) wcslen (password);
		}
		identity.Flags = SEC_WINNT_AUTH_IDENTITY_UNICODE;
	} else {
		user = NULL;
	}

	hr = IUnknown_QueryInterface (object, &IID_IUnknown, (void **) &unknown);
	if (FAILED (hr))
		return hr;

	if (explicit_security) {
		service = RPC_C_AUTHN_GSS_NEGOTIATE;
		authorization = RPC_C_AUTHZ_NONE;
	} else if (service == RPC_C_AUTHN_WINNT) {
		principal = NULL;
	}

	if (!user) {
		/* The token of the thread: static cloaking also uses the one of SetSecurity. */
		if (!set_blanket (object, service, authorization, principal, authn_level, imp_level, NULL, EOAC_STATIC_CLOAKING, &hr))
			hr = E_NOINTERFACE;
		else if (SUCCEEDED (hr))
			hr = S_OK;
	} else if (!set_blanket (object, service, authorization, principal, authn_level, imp_level, &identity, EOAC_NONE, &hr)) {
		hr = E_NOINTERFACE;
	} else {
		/* QueryInterface is a remote call too, and it uses the security of IUnknown. */
		if (set_blanket (unknown, service, authorization, principal, authn_level, imp_level, &identity, EOAC_NONE, &unknown_hr) && SUCCEEDED (hr))
			hr = unknown_hr;
	}

	IUnknown_Release (unknown);
	return hr;
}

/*
 * IWbemLocator, IWbemServices and IEnumWbemClassObject
 *
 * System.Management gives the authentication level first, except to
 * ConnectServerWmi and to the Bless functions.
 */

HRESULT WINAPI
BlessIWbemServices (IWbemServices *services, BSTR user, BSTR password, BSTR authority, DWORD imp_level, DWORD authn_level)
{
	if (!services)
		return E_INVALIDARG;
	return secure_proxy ((IUnknown *) services, user, password, authority, imp_level, authn_level);
}

HRESULT WINAPI
BlessIWbemServicesObject (IUnknown *object, BSTR user, BSTR password, BSTR authority, DWORD imp_level, DWORD authn_level)
{
	if (!object)
		return E_INVALIDARG;
	return secure_proxy (object, user, password, authority, imp_level, authn_level);
}

/*
 * Windows gives proxies, and a proxy always has IClientSecurity. The WMI of
 * Wine and ReactOS runs in this process, and some of its objects do not: there
 * is no connection to secure then, so this is not an error.
 */
static BOOL
is_in_process_wmi (IUnknown *object)
{
	HMODULE owner, wbemprox = GetModuleHandleW (L"wbemprox.dll");

	return wbemprox && GetModuleHandleExW (GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT, (LPCWSTR) object->lpVtbl, &owner) && owner == wbemprox;
}

/*
 * Secure and wrap the object that a call returned. When that is not possible,
 * release it and set *result to NULL.
 */
static HRESULT
give_result (HRESULT call_result, IUnknown *object, void *result, const IID *iid, const void *vtbl, const WCHAR *user, const WCHAR *password, const WCHAR *authority, DWORD imp_level, DWORD authn_level)
{
	HRESULT hr = call_result;

	*(void **) result = NULL;
	if (SUCCEEDED (hr) && !object)
		return E_INVALIDARG;

	if (SUCCEEDED (hr)) {
		hr = secure_proxy (object, user, password, authority, imp_level, authn_level);
		if (hr == E_NOINTERFACE && is_in_process_wmi (object))
			hr = S_OK;
	}
	if (FAILED (hr)) {
		if (object)
			IUnknown_Release (object);
		return hr;
	}

	hr = wrap_object (&object, iid, vtbl);
	*(void **) result = object;
	return hr;
}

#define GIVE_RESULT(hr, object, result, iid, vtbl) \
	give_result (hr, (IUnknown *) (object), result, iid, vtbl, user, password, authority, imp_level, authn_level)

HRESULT WINAPI
ConnectServerWmi (BSTR resource, BSTR user, BSTR password, BSTR locale, LONG flags, BSTR authority, IWbemContext *context, IWbemServices **services, DWORD imp_level, DWORD authn_level)
{
	IWbemServices *object = NULL;
	IWbemLocator *locator;
	HRESULT hr;

	if (!services)
		return E_INVALIDARG;

	hr = CoCreateInstance (&CLSID_WbemLocator, NULL, CLSCTX_INPROC_SERVER, &IID_IWbemLocator, (void **) &locator);
	if (FAILED (hr))
		return hr;

	hr = IWbemLocator_ConnectServer (locator, resource, user, password, locale, flags, authority, context, &object);
	IWbemLocator_Release (locator);
	return GIVE_RESULT (hr, object, services, &IID_IWbemServices, &services_vtbl);
}

HRESULT WINAPI
CreateInstanceEnumWmi (BSTR filter, LONG flags, IWbemContext *context, IEnumWbemClassObject **result, DWORD authn_level, DWORD imp_level, IWbemServices *services, BSTR user, BSTR password, BSTR authority)
{
	IEnumWbemClassObject *object = NULL;
	HRESULT hr;

	if (!services || !result)
		return E_INVALIDARG;
	hr = IWbemServices_CreateInstanceEnum (services, filter, flags, context, &object);
	return GIVE_RESULT (hr, object, result, &IID_IEnumWbemClassObject, &enumerator_vtbl);
}

HRESULT WINAPI
CreateClassEnumWmi (BSTR superclass, LONG flags, IWbemContext *context, IEnumWbemClassObject **result, DWORD authn_level, DWORD imp_level, IWbemServices *services, BSTR user, BSTR password, BSTR authority)
{
	IEnumWbemClassObject *object = NULL;
	HRESULT hr;

	if (!services || !result)
		return E_INVALIDARG;
	hr = IWbemServices_CreateClassEnum (services, superclass, flags, context, &object);
	return GIVE_RESULT (hr, object, result, &IID_IEnumWbemClassObject, &enumerator_vtbl);
}

HRESULT WINAPI
ExecQueryWmi (BSTR language, BSTR query, LONG flags, IWbemContext *context, IEnumWbemClassObject **result, DWORD authn_level, DWORD imp_level, IWbemServices *services, BSTR user, BSTR password, BSTR authority)
{
	IEnumWbemClassObject *object = NULL;
	HRESULT hr;

	if (!services || !result)
		return E_INVALIDARG;
	hr = IWbemServices_ExecQuery (services, language, query, flags, context, &object);
	return GIVE_RESULT (hr, object, result, &IID_IEnumWbemClassObject, &enumerator_vtbl);
}

HRESULT WINAPI
ExecNotificationQueryWmi (BSTR language, BSTR query, LONG flags, IWbemContext *context, IEnumWbemClassObject **result, DWORD authn_level, DWORD imp_level, IWbemServices *services, BSTR user, BSTR password, BSTR authority)
{
	IEnumWbemClassObject *object = NULL;
	HRESULT hr;

	if (!services || !result)
		return E_INVALIDARG;
	hr = IWbemServices_ExecNotificationQuery (services, language, query, flags, context, &object);
	return GIVE_RESULT (hr, object, result, &IID_IEnumWbemClassObject, &enumerator_vtbl);
}

/* The WMI of some systems gives no result object when the call succeeds. */

HRESULT WINAPI
PutInstanceWmi (IWbemClassObject *instance, LONG flags, IWbemContext *context, IWbemCallResult **result, DWORD authn_level, DWORD imp_level, IWbemServices *services, BSTR user, BSTR password, BSTR authority)
{
	IWbemCallResult *object = NULL;
	HRESULT hr;

	if (!services)
		return E_INVALIDARG;
	hr = IWbemServices_PutInstance (services, instance, flags, context, result ? &object : NULL);
	if (!result)
		return hr;
	if (SUCCEEDED (hr) && !object) {
		*result = NULL;
		return hr;
	}
	return GIVE_RESULT (hr, object, result, &IID_IWbemCallResult, &call_result_vtbl);
}

HRESULT WINAPI
PutClassWmi (IWbemClassObject *class_object, LONG flags, IWbemContext *context, IWbemCallResult **result, DWORD authn_level, DWORD imp_level, IWbemServices *services, BSTR user, BSTR password, BSTR authority)
{
	IWbemCallResult *object = NULL;
	HRESULT hr;

	if (!services)
		return E_INVALIDARG;
	hr = IWbemServices_PutClass (services, class_object, flags, context, result ? &object : NULL);
	if (!result)
		return hr;
	if (SUCCEEDED (hr) && !object) {
		*result = NULL;
		return hr;
	}
	return GIVE_RESULT (hr, object, result, &IID_IWbemCallResult, &call_result_vtbl);
}

HRESULT WINAPI
CloneEnumWbemClassObject (IEnumWbemClassObject **result, DWORD authn_level, DWORD imp_level, IEnumWbemClassObject *enumerator, BSTR user, BSTR password, BSTR authority)
{
	IEnumWbemClassObject *object = NULL;
	HRESULT hr;

	if (!enumerator || !result)
		return E_INVALIDARG;
	hr = IEnumWbemClassObject_Clone (enumerator, &object);
	return GIVE_RESULT (hr, object, result, &IID_IEnumWbemClassObject, &enumerator_vtbl);
}

/*
 * IWbemClassObject and IWbemObjectAccess
 */

HRESULT WINAPI
GetQualifierSet (int vfunc, IWbemClassObject *object, IWbemQualifierSet **qualifiers)
{
	return IWbemClassObject_GetQualifierSet (object, qualifiers);
}

HRESULT WINAPI
Get (int vfunc, IWbemClassObject *object, LPCWSTR name, LONG flags, VARIANT *value, CIMTYPE *type, LONG *flavor)
{
	return IWbemClassObject_Get (object, name, flags, value, type, flavor);
}

HRESULT WINAPI
Put (int vfunc, IWbemClassObject *object, LPCWSTR name, LONG flags, VARIANT *value, CIMTYPE type)
{
	return IWbemClassObject_Put (object, name, flags, value, type);
}

HRESULT WINAPI
Delete (int vfunc, IWbemClassObject *object, LPCWSTR name)
{
	return IWbemClassObject_Delete (object, name);
}

HRESULT WINAPI
GetNames (int vfunc, IWbemClassObject *object, LPCWSTR qualifier_name, LONG flags, VARIANT *qualifier_value, SAFEARRAY **names)
{
	return IWbemClassObject_GetNames (object, qualifier_name, flags, qualifier_value, names);
}

HRESULT WINAPI
BeginEnumeration (int vfunc, IWbemClassObject *object, LONG flags)
{
	return IWbemClassObject_BeginEnumeration (object, flags);
}

HRESULT WINAPI
Next (int vfunc, IWbemClassObject *object, LONG flags, BSTR *name, VARIANT *value, CIMTYPE *type, LONG *flavor)
{
	return IWbemClassObject_Next (object, flags, name, value, type, flavor);
}

HRESULT WINAPI
EndEnumeration (int vfunc, IWbemClassObject *object)
{
	return IWbemClassObject_EndEnumeration (object);
}

HRESULT WINAPI
GetPropertyQualifierSet (int vfunc, IWbemClassObject *object, LPCWSTR property, IWbemQualifierSet **qualifiers)
{
	return IWbemClassObject_GetPropertyQualifierSet (object, property, qualifiers);
}

HRESULT WINAPI
Clone (int vfunc, IWbemClassObject *object, IWbemClassObject **copy)
{
	return IWbemClassObject_Clone (object, copy);
}

HRESULT WINAPI
GetObjectText (int vfunc, IWbemClassObject *object, LONG flags, BSTR *text)
{
	return IWbemClassObject_GetObjectText (object, flags, text);
}

HRESULT WINAPI
SpawnDerivedClass (int vfunc, IWbemClassObject *object, LONG flags, IWbemClassObject **new_class)
{
	return IWbemClassObject_SpawnDerivedClass (object, flags, new_class);
}

HRESULT WINAPI
SpawnInstance (int vfunc, IWbemClassObject *object, LONG flags, IWbemClassObject **new_instance)
{
	return IWbemClassObject_SpawnInstance (object, flags, new_instance);
}

HRESULT WINAPI
CompareTo (int vfunc, IWbemClassObject *object, LONG flags, IWbemClassObject *other)
{
	return IWbemClassObject_CompareTo (object, flags, other);
}

HRESULT WINAPI
GetPropertyOrigin (int vfunc, IWbemClassObject *object, LPCWSTR name, BSTR *class_name)
{
	return IWbemClassObject_GetPropertyOrigin (object, name, class_name);
}

HRESULT WINAPI
InheritsFrom (int vfunc, IWbemClassObject *object, LPCWSTR ancestor)
{
	return IWbemClassObject_InheritsFrom (object, ancestor);
}

HRESULT WINAPI
GetMethod (int vfunc, IWbemClassObject *object, LPCWSTR name, LONG flags, IWbemClassObject **in_signature, IWbemClassObject **out_signature)
{
	return IWbemClassObject_GetMethod (object, name, flags, in_signature, out_signature);
}

HRESULT WINAPI
PutMethod (int vfunc, IWbemClassObject *object, LPCWSTR name, LONG flags, IWbemClassObject *in_signature, IWbemClassObject *out_signature)
{
	return IWbemClassObject_PutMethod (object, name, flags, in_signature, out_signature);
}

HRESULT WINAPI
DeleteMethod (int vfunc, IWbemClassObject *object, LPCWSTR name)
{
	return IWbemClassObject_DeleteMethod (object, name);
}

HRESULT WINAPI
BeginMethodEnumeration (int vfunc, IWbemClassObject *object, LONG flags)
{
	return IWbemClassObject_BeginMethodEnumeration (object, flags);
}

HRESULT WINAPI
NextMethod (int vfunc, IWbemClassObject *object, LONG flags, BSTR *name, IWbemClassObject **in_signature, IWbemClassObject **out_signature)
{
	return IWbemClassObject_NextMethod (object, flags, name, in_signature, out_signature);
}

HRESULT WINAPI
EndMethodEnumeration (int vfunc, IWbemClassObject *object)
{
	return IWbemClassObject_EndMethodEnumeration (object);
}

HRESULT WINAPI
GetMethodQualifierSet (int vfunc, IWbemClassObject *object, LPCWSTR method, IWbemQualifierSet **qualifiers)
{
	return IWbemClassObject_GetMethodQualifierSet (object, method, qualifiers);
}

HRESULT WINAPI
GetMethodOrigin (int vfunc, IWbemClassObject *object, LPCWSTR name, BSTR *class_name)
{
	return IWbemClassObject_GetMethodOrigin (object, name, class_name);
}

HRESULT WINAPI
GetPropertyHandle (int vfunc, IWbemObjectAccess *object, LPCWSTR name, CIMTYPE *type, LONG *handle)
{
	return IWbemObjectAccess_GetPropertyHandle (object, name, type, handle);
}

HRESULT WINAPI
WritePropertyValue (int vfunc, IWbemObjectAccess *object, LONG handle, LONG size, const BYTE *data)
{
	return IWbemObjectAccess_WritePropertyValue (object, handle, size, data);
}

/*
 * IWbemQualifierSet
 */

HRESULT WINAPI
QualifierSet_Get (int vfunc, IWbemQualifierSet *qualifiers, LPCWSTR name, LONG flags, VARIANT *value, LONG *flavor)
{
	return IWbemQualifierSet_Get (qualifiers, name, flags, value, flavor);
}

HRESULT WINAPI
QualifierSet_Put (int vfunc, IWbemQualifierSet *qualifiers, LPCWSTR name, VARIANT *value, LONG flavor)
{
	return IWbemQualifierSet_Put (qualifiers, name, value, flavor);
}

HRESULT WINAPI
QualifierSet_Delete (int vfunc, IWbemQualifierSet *qualifiers, LPCWSTR name)
{
	return IWbemQualifierSet_Delete (qualifiers, name);
}

HRESULT WINAPI
QualifierSet_GetNames (int vfunc, IWbemQualifierSet *qualifiers, LONG flags, SAFEARRAY **names)
{
	return IWbemQualifierSet_GetNames (qualifiers, flags, names);
}

HRESULT WINAPI
QualifierSet_BeginEnumeration (int vfunc, IWbemQualifierSet *qualifiers, LONG flags)
{
	return IWbemQualifierSet_BeginEnumeration (qualifiers, flags);
}

HRESULT WINAPI
QualifierSet_Next (int vfunc, IWbemQualifierSet *qualifiers, LONG flags, BSTR *name, VARIANT *value, LONG *flavor)
{
	return IWbemQualifierSet_Next (qualifiers, flags, name, value, flavor);
}

HRESULT WINAPI
QualifierSet_EndEnumeration (int vfunc, IWbemQualifierSet *qualifiers)
{
	return IWbemQualifierSet_EndEnumeration (qualifiers);
}


/* System.Management has declarations for the functions below, but it does not call them. */

HRESULT WINAPI
ReadPropertyValue (int vfunc, IWbemObjectAccess *object, LONG handle, LONG size, LONG *read, BYTE *data)
{
	return IWbemObjectAccess_ReadPropertyValue (object, handle, size, read, data);
}

HRESULT WINAPI
ReadDWORD (int vfunc, IWbemObjectAccess *object, LONG handle, DWORD *value)
{
	return IWbemObjectAccess_ReadDWORD (object, handle, value);
}

HRESULT WINAPI
WriteDWORD (int vfunc, IWbemObjectAccess *object, LONG handle, DWORD value)
{
	return IWbemObjectAccess_WriteDWORD (object, handle, value);
}

HRESULT WINAPI
ReadQWORD (int vfunc, IWbemObjectAccess *object, LONG handle, ULONGLONG *value)
{
	return IWbemObjectAccess_ReadQWORD (object, handle, value);
}

HRESULT WINAPI
WriteQWORD (int vfunc, IWbemObjectAccess *object, LONG handle, ULONGLONG value)
{
	return IWbemObjectAccess_WriteQWORD (object, handle, value);
}

HRESULT WINAPI
WriteSingle (int vfunc, IWbemObjectAccess *object, LONG handle, FLOAT value)
{
	DWORD bits;

	CopyMemory (&bits, &value, sizeof (bits));
	return IWbemObjectAccess_WriteDWORD (object, handle, bits);
}

HRESULT WINAPI
WriteDouble (int vfunc, IWbemObjectAccess *object, LONG handle, DOUBLE value)
{
	ULONGLONG bits;

	CopyMemory (&bits, &value, sizeof (bits));
	return IWbemObjectAccess_WriteQWORD (object, handle, bits);
}

HRESULT WINAPI
GetPropertyInfoByHandle (int vfunc, IWbemObjectAccess *object, LONG handle, BSTR *name, CIMTYPE *type)
{
	return IWbemObjectAccess_GetPropertyInfoByHandle (object, handle, name, type);
}

HRESULT WINAPI
Lock (int vfunc, IWbemObjectAccess *object, LONG flags)
{
	return IWbemObjectAccess_Lock (object, flags);
}

HRESULT WINAPI
Unlock (int vfunc, IWbemObjectAccess *object, LONG flags)
{
	return IWbemObjectAccess_Unlock (object, flags);
}

/*
 * Asynchronous calls: an IWbemObjectSink that gives the objects one by one to
 * the sink of System.Management.
 */

typedef struct {
	IWbemObjectSink IWbemObjectSink_iface;
	LONG ref;
	WmiEventSource *source;
} ForwarderSink;

static HRESULT STDMETHODCALLTYPE
sink_query_interface (IWbemObjectSink *iface, REFIID iid, void **object)
{
	if (!object)
		return E_POINTER;

	if (IsEqualIID (iid, &IID_IUnknown) || IsEqualIID (iid, &IID_IWbemObjectSink)) {
		IWbemObjectSink_AddRef (iface);
		*object = iface;
		return S_OK;
	}

	*object = NULL;
	return E_NOINTERFACE;
}

static ULONG STDMETHODCALLTYPE
sink_add_ref (IWbemObjectSink *iface)
{
	return InterlockedIncrement (&((ForwarderSink *) iface)->ref);
}

static ULONG STDMETHODCALLTYPE
sink_release (IWbemObjectSink *iface)
{
	ForwarderSink *sink = (ForwarderSink *) iface;
	ULONG ref = InterlockedDecrement (&sink->ref);

	if (ref == 0) {
		sink->source->lpVtbl->Release (sink->source);
		CoTaskMemFree (sink);
	}
	return ref;
}

/* WMI stops the call when the sink returns an error. */
static HRESULT STDMETHODCALLTYPE
sink_indicate (IWbemObjectSink *iface, LONG count, IWbemClassObject **objects)
{
	ForwarderSink *sink = (ForwarderSink *) iface;
	HRESULT hr = S_OK;
	LONG i;

	for (i = 0; i < count && SUCCEEDED (hr); i++)
		hr = sink->source->lpVtbl->Indicate (sink->source, objects [i]);
	return hr;
}

static HRESULT STDMETHODCALLTYPE
sink_set_status (IWbemObjectSink *iface, LONG flags, HRESULT result, BSTR message, IWbemClassObject *error)
{
	ForwarderSink *sink = (ForwarderSink *) iface;

	return sink->source->lpVtbl->SetStatus (sink->source, flags, result, message, error);
}

static IWbemObjectSinkVtbl sink_vtbl = {
	sink_query_interface,
	sink_add_ref,
	sink_release,
	sink_indicate,
	sink_set_status
};

/*
 * Another computer cannot always authenticate to this process. The process of
 * the unsecured apartment (unsecapp.exe) accepts its calls and forwards them.
 */
static HRESULT
create_remote_stub (IWbemObjectSink *sink, IUnknown **stub)
{
	IUnsecuredApartment *apartment;
	IUnknown *object = NULL;
	HRESULT hr;

	hr = CoCreateInstance (&CLSID_UnsecuredApartment, NULL, CLSCTX_ALL, &IID_IUnsecuredApartment, (void **) &apartment);
	if (FAILED (hr))
		return hr;

	hr = IUnsecuredApartment_CreateObjectStub (apartment, (IUnknown *) sink, &object);
	IUnsecuredApartment_Release (apartment);
	if (FAILED (hr))
		return hr;
	if (!object)
		return E_FAIL;

	hr = IUnknown_QueryInterface (object, &IID_IWbemObjectSink, (void **) stub);
	IUnknown_Release (object);
	return hr;
}

HRESULT WINAPI
GetDemultiplexedStub (IUnknown *object, BOOLEAN is_local, IUnknown **stub)
{
	WmiEventSource *source;
	ForwarderSink *sink;
	HRESULT hr;

	if (!object || !stub)
		return E_FAIL;

	hr = IUnknown_QueryInterface (object, &iid_wmi_event_source, (void **) &source);
	if (FAILED (hr))
		return hr;

	sink = (ForwarderSink *) CoTaskMemAlloc (sizeof (*sink));
	if (!sink) {
		source->lpVtbl->Release (source);
		return E_OUTOFMEMORY;
	}
	sink->IWbemObjectSink_iface.lpVtbl = &sink_vtbl;
	sink->ref = 1;
	sink->source = source;

	if (!is_local) {
		hr = create_remote_stub (&sink->IWbemObjectSink_iface, stub);
		/*
		 * A system without unsecapp.exe has no WMI for other computers
		 * either, so nobody needs the stub: use the sink itself.
		 */
		if (hr != REGDB_E_CLASSNOTREG) {
			IWbemObjectSink_Release (&sink->IWbemObjectSink_iface);
			return hr;
		}
	}

	*stub = (IUnknown *) &sink->IWbemObjectSink_iface;
	return S_OK;
}

/*
 * Thread token, for ConnectionOptions.EnablePrivileges
 */

/* Fails when there is nothing to enable. */
static BOOL
enable_all_privileges (HANDLE token)
{
	TOKEN_PRIVILEGES *privileges;
	BOOL result = FALSE;
	DWORD size = 0, disabled = 0, i;

	if (GetTokenInformation (token, TokenPrivileges, NULL, 0, &size) || GetLastError () != ERROR_INSUFFICIENT_BUFFER)
		return FALSE;

	privileges = (TOKEN_PRIVILEGES *) CoTaskMemAlloc (size);
	if (!privileges)
		return FALSE;

	if (GetTokenInformation (token, TokenPrivileges, privileges, size, &size)) {
		for (i = 0; i < privileges->PrivilegeCount; i++) {
			if (privileges->Privileges [i].Attributes & SE_PRIVILEGE_ENABLED)
				continue;
			privileges->Privileges [i].Attributes |= SE_PRIVILEGE_ENABLED;
			disabled++;
		}
		result = disabled && AdjustTokenPrivileges (token, FALSE, privileges, 0, NULL, NULL);
	}

	CoTaskMemFree (privileges);
	return result;
}

/*
 * Give the thread a token with every privilege enabled. *need_to_reset is TRUE
 * when the thread already had a token, for ResetSecurity to give it back. When it
 * had none, the thread keeps the new one, as with .NET Framework.
 */
HRESULT WINAPI
SetSecurity (BOOLEAN *need_to_reset, HANDLE *thread_token)
{
	SECURITY_IMPERSONATION_LEVEL level = SecurityImpersonation;
	HANDLE original = NULL, source, token;
	BOOL done = FALSE;
	DWORD size;

	if (!need_to_reset || !thread_token)
		return E_FAIL;
	*need_to_reset = FALSE;
	*thread_token = NULL;

	if (OpenThreadToken (GetCurrentThread (), TOKEN_QUERY | TOKEN_DUPLICATE | TOKEN_IMPERSONATE, TRUE, &original))
		source = original;
	else if (GetLastError () != ERROR_NO_TOKEN || !OpenProcessToken (GetCurrentProcess (), TOKEN_QUERY | TOKEN_DUPLICATE, &source))
		return E_FAIL;

	/* A thread that may delegate must still be able to. */
	if ((!original || GetTokenInformation (original, TokenImpersonationLevel, &level, sizeof (level), &size)) &&
	    DuplicateTokenEx (source, TOKEN_QUERY | TOKEN_IMPERSONATE | TOKEN_ADJUST_PRIVILEGES, NULL, level, TokenImpersonation, &token)) {
		done = enable_all_privileges (token) && SetThreadToken (NULL, token);
		CloseHandle (token);
	}

	if (done && original) {
		*need_to_reset = TRUE;
		*thread_token = original;
	} else {
		CloseHandle (source);
	}
	return done ? S_OK : E_FAIL;
}

/* Takes the handle, even when the thread cannot have it back. */
HRESULT WINAPI
ResetSecurity (HANDLE thread_token)
{
	BOOL done = SetThreadToken (NULL, thread_token);

	if (thread_token)
		CloseHandle (thread_token);
	return done ? S_OK : E_UNEXPECTED;
}

/*
 * Others
 */

HRESULT WINAPI
GetCurrentApartmentType (int vfunc, IComThreadingInfo *info, APTTYPE *type)
{
	return IComThreadingInfo_GetCurrentApartmentType (info, type);
}

/*
 * WMI gives its __ExtendedStatus object as the error. System.Management asks
 * it for IWbemClassObject, so it must not be wrapped. The library of .NET
 * Framework recognizes it by the class that unmarshals it.
 */
static BOOL
is_wmi_object (IUnknown *object)
{
	static const CLSID wbem_class_object_proxy = { 0x4590f812, 0x1d3a, 0x11d0, { 0x89, 0x1f, 0x00, 0xaa, 0x00, 0x4b, 0x2e, 0x24 } };
	IMarshal *marshal;
	CLSID clsid;
	HRESULT hr;

	if (FAILED (IUnknown_QueryInterface (object, &IID_IMarshal, (void **) &marshal)))
		return FALSE;
	hr = IMarshal_GetUnmarshalClass (marshal, &IID_IWbemClassObject, NULL, MSHCTX_INPROC, NULL, MSHLFLAGS_NORMAL, &clsid);
	IMarshal_Release (marshal);
	return SUCCEEDED (hr) && IsEqualCLSID (&clsid, &wbem_class_object_proxy);
}

/* Exported as GetErrorInfo. (IErrorInfo *) -1 tells Marshal.ThrowExceptionForHR that there is none. */
IErrorInfo * WINAPI
wminet_utils_GetErrorInfo (void)
{
	IErrorInfo *info = NULL;

	if (GetErrorInfo (0, &info) != S_OK || !info)
		return (IErrorInfo *) (LONG_PTR) -1;
	if (!is_wmi_object ((IUnknown *) info) && FAILED (wrap_object ((IUnknown **) &info, &IID_IErrorInfo, &error_info_vtbl)))
		return (IErrorInfo *) (LONG_PTR) -1;
	return info;
}

/* TRUE: the other functions give the objects of WMI, without a wrapper. */
HRESULT WINAPI
Initialize (BOOLEAN allow_management_object_qi)
{
	InterlockedExchange (&give_inner_objects, allow_management_object_qi != FALSE);
	return S_OK;
}

/* Create the key of the decoupled providers, and let everybody register one there. */
LONG WINAPI
VerifyClientKey (void)
{
	static const WCHAR path [] = L"SOFTWARE\\Microsoft\\WBEM\\Transports\\Decoupled\\Client";
	/* Everybody can read, set values and create keys; the owner of a key can do all in it */
	static const WCHAR dacl [] = L"D:(A;;CCDCLCSWRC;;;WD)(A;OICINPIO;KA;;;CO)(A;OICI;KA;;;BA)(A;OICI;KA;;;SY)";
	PSECURITY_DESCRIPTOR descriptor;
	LONG error;
	HKEY key;

	if (!ConvertStringSecurityDescriptorToSecurityDescriptorW (dacl, SDDL_REVISION_1, &descriptor, NULL))
		return GetLastError ();

	error = RegCreateKeyExW (HKEY_LOCAL_MACHINE, path, 0, NULL, REG_OPTION_NON_VOLATILE, KEY_ALL_ACCESS, NULL, &key, NULL);
	if (error == ERROR_SUCCESS) {
		error = RegSetKeySecurity (key, DACL_SECURITY_INFORMATION, descriptor);
		RegCloseKey (key);
	}
	LocalFree (descriptor);
	return error;
}
