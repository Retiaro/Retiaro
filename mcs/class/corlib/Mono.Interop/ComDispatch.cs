//
// Mono.Interop.ComDispatch
//
// Late-bound calls and enumeration on COM objects, through IDispatch.
//
// Authors:
//   Piery Garot <piery@garot.net>
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//

#if FEATURE_COMINTEROP
using System;
using System.Collections;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.CustomMarshalers;

namespace Mono.Interop
{
	static unsafe class ComDispatch
	{
		const int DISPID_VALUE = 0;
		const int DISPID_PROPERTYPUT = -3;
		const int DISPID_NEWENUM = -4;

		const int DISP_E_EXCEPTION = unchecked ((int) 0x80020009);

		const short DISPATCH_METHOD = 1;
		const short DISPATCH_PROPERTYGET = 2;
		const short DISPATCH_PROPERTYPUT = 4;
		const short DISPATCH_PROPERTYPUTREF = 8;

		const int LOCALE_USER_DEFAULT = 0x400;

		[ComImport]
		[Guid ("00020400-0000-0000-C000-000000000046")]
		[InterfaceType (ComInterfaceType.InterfaceIsIUnknown)]
		interface IDispatchMethods
		{
			[PreserveSig]
			int GetTypeInfoCount (int* count);
			[PreserveSig]
			int GetTypeInfo (int index, int lcid, IntPtr* info);
			[PreserveSig]
			int GetIDsOfNames (Guid* riid, IntPtr* names, int count, int lcid, int* ids);
			[PreserveSig]
			int Invoke (int id, Guid* riid, int lcid, short flags, DispParams* parameters, Variant* result, ExcepInfo* info, int* argError);
		}

		struct DispParams
		{
			public Variant* Args;
			public int* NamedArgs;
			public int ArgCount;
			public int NamedArgCount;
		}

#pragma warning disable 169, 649
		struct ExcepInfo
		{
			public ushort Code;
			ushort reserved;
			public IntPtr Source;
			public IntPtr Description;
			public IntPtr HelpFile;
			public int HelpContext;
			IntPtr reservedPointer;
			public IntPtr DeferredFillIn;
			public int SCode;
		}
#pragma warning restore 169, 649

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int DeferredFillInDelegate (ExcepInfo* info);

		[DllImport ("oleaut32.dll")]
		internal static extern int VariantClear (Variant* variant);

		static IDispatchMethods GetDispatch (object target)
		{
			var dispatch = target as IDispatchMethods;
			if (dispatch == null)
				throw new TargetInvocationException ("COM target does not implement IDispatch.", null);
			return dispatch;
		}

		// Type.InvokeMember on a COM object.
		// byRef tells which arguments are passed by reference; their new values are stored in args.
		// The names in namedParams are those of the first arguments.
		public static object InvokeMember (object target, string name, BindingFlags flags, object[] args, bool[] byRef, int lcid, string[] namedParams)
		{
			var dispatch = GetDispatch (target);
			int nameCount = namedParams == null ? 0 : namedParams.Length;

			var ids = new int [nameCount + 1];
			GetIds (dispatch, name, namedParams, lcid, ids);
			int id = ids [0];

			short kind = 0;
			if ((flags & BindingFlags.InvokeMethod) != 0)
				kind |= DISPATCH_METHOD;
			if ((flags & BindingFlags.GetProperty) != 0)
				kind |= DISPATCH_PROPERTYGET;
			if ((flags & BindingFlags.SetProperty) != 0)
				kind |= DISPATCH_PROPERTYPUT | DISPATCH_PROPERTYPUTREF;
			if ((flags & BindingFlags.PutDispProperty) != 0)
				kind |= DISPATCH_PROPERTYPUT;
			if ((flags & BindingFlags.PutRefDispProperty) != 0)
				kind |= DISPATCH_PROPERTYPUTREF;
			if (id == DISPID_NEWENUM && (kind & DISPATCH_METHOD) != 0)
				kind |= DISPATCH_PROPERTYGET;

			return Invoke (dispatch, id, kind, lcid, args, byRef, ids, nameCount, (flags & BindingFlags.IgnoreReturn) != 0);
		}

		static void GetIds (IDispatchMethods dispatch, string name, string[] namedParams, int lcid, int[] ids)
		{
			int count = ids.Length;

			if (TryParseId (name, out ids [0])) {
				if (name.Length == 0 && count > 1)
					throw new NotSupportedException ("Invoking default method with named arguments is not supported.");
				for (int i = 1; i < count; i++) {
					string param = namedParams [i - 1];
					if (string.IsNullOrEmpty (param) || !TryParseId (param, out ids [i]))
						throw new ArgumentException ("All named parameters must be specified as [DISPID=XXX] when invoking on a standard members specified as [DISPID=XXX}.");
				}
				return;
			}

			var names = new IntPtr [count];
			try {
				names [0] = Marshal.StringToCoTaskMemUni (name);
				for (int i = 1; i < count; i++) {
					if (namedParams [i - 1] == null)
						throw new ArgumentException (Environment.GetResourceString ("Arg_NamedParamNull"), "namedParams");
					names [i] = Marshal.StringToCoTaskMemUni (namedParams [i - 1]);
				}

				Guid iid = Guid.Empty;
				int hr;
				fixed (IntPtr* pnames = names)
				fixed (int* pids = ids)
					hr = dispatch.GetIDsOfNames (&iid, pnames, count, lcid, pids);
				if (hr < 0)
					throw GetException (hr);
			} finally {
				foreach (var p in names)
					Marshal.FreeCoTaskMem (p);
			}
		}

		// An empty name is the default member, and "[DISPID=n]" is the member n.
		static bool TryParseId (string name, out int id)
		{
			const string prefix = "[DISPID=";

			id = DISPID_VALUE;
			if (name.Length == 0)
				return true;
			if (!name.StartsWith (prefix, StringComparison.OrdinalIgnoreCase))
				return false;

			int i = prefix.Length;
			bool negative = i < name.Length && name [i] == '-';
			if (negative)
				i++;
			for (; i < name.Length && name [i] >= '0' && name [i] <= '9'; i++)
				id = unchecked (id * 10 + (name [i] - '0'));
			if (negative)
				id = unchecked (-id);
			return true;
		}

		static object Invoke (IDispatchMethods dispatch, int id, short kind, int lcid, object[] args, bool[] byRef, int[] ids, int nameCount, bool ignoreReturn)
		{
			int argCount = args == null ? 0 : args.Length;
			bool isPut = (kind & (DISPATCH_PROPERTYPUT | DISPATCH_PROPERTYPUTREF)) != 0;

			// The arguments, the values of those passed by reference, and the result.
			var variants = new Variant [argCount * 2 + 1];
			// The value of a property has a name too.
			int putCount = isPut && argCount > nameCount ? 1 : 0;
			var namedIds = new int [nameCount + 1];

			fixed (Variant* pargs = variants)
			fixed (int* pnamedIds = namedIds) {
				Variant* values = pargs + argCount;
				Variant* result = values + argCount;
				try {
					// The value of a property comes first, then the named arguments, in order,
					// then the others from the last to the first.
					for (int i = 0; i < argCount; i++) {
						Variant* arg = pargs;
						if (i < nameCount)
							arg += putCount + i;
						else if (putCount == 0 || i != argCount - 1)
							arg += nameCount + argCount - 1 - i;
						if (byRef != null && i < byRef.Length && byRef [i])
							SetByRef (arg, values + i, args [i]);
						else
							arg->SetValue (args [i]);
					}

					var parameters = new DispParams ();
					parameters.Args = pargs;
					parameters.ArgCount = argCount;
					parameters.NamedArgs = pnamedIds;
					if (putCount != 0)
						pnamedIds [0] = DISPID_PROPERTYPUT;
					for (int i = 0; i < nameCount; i++)
						pnamedIds [i + putCount] = ids [i + 1];
					parameters.NamedArgCount = nameCount + putCount;

					Guid iid = Guid.Empty;
					var info = new ExcepInfo ();
					int argError = 0;
					int hr = dispatch.Invoke (id, &iid, lcid, kind, &parameters, ignoreReturn ? null : result, &info, &argError);

					// Writing a decimal by reference overwrites the type of the variant.
					for (int i = 0; i < argCount; i++) {
						if (pargs [i].vt == (short) (VarEnum.VT_DECIMAL | VarEnum.VT_BYREF))
							((Variant*) pargs [i].pdispVal)->vt = (short) VarEnum.VT_DECIMAL;
					}

					if (hr < 0)
						throw new TargetInvocationException (hr == DISP_E_EXCEPTION ? GetException (&info) : GetException (hr));

					for (int i = 0; i < argCount; i++) {
						if (byRef != null && i < byRef.Length && byRef [i])
							args [i] = values [i].GetValue ();
					}

					object value = result->GetValue ();
					if (id == DISPID_NEWENUM)
						value = EnumeratorViewOfEnumVariant.Wrap (value);
					return value;
				} finally {
					for (int i = 0; i < variants.Length; i++)
						VariantClear (pargs + i);
				}
			}
		}

		static void SetByRef (Variant* arg, Variant* value, object obj)
		{
			if (obj is VariantWrapper) {
				value->SetValue (((VariantWrapper) obj).WrappedObject);
			} else {
				value->SetValue (obj);
				var type = (VarEnum) value->vt;
				if (type == VarEnum.VT_NULL) {
					arg->vt = value->vt;
					return;
				}
				if (type != VarEnum.VT_EMPTY) {
					arg->vt = (short) (type | VarEnum.VT_BYREF);
					// A decimal fills the whole variant.
					arg->pdispVal = type == VarEnum.VT_DECIMAL ? (IntPtr) value : (IntPtr) (&value->pdispVal);
					return;
				}
			}
			arg->vt = (short) (VarEnum.VT_VARIANT | VarEnum.VT_BYREF);
			arg->pdispVal = (IntPtr) value;
		}

		static Exception GetException (int hr)
		{
			return Marshal.GetExceptionForHR (hr, (IntPtr) (-1));
		}

		static Exception GetException (ExcepInfo* info)
		{
			if (info->DeferredFillIn != IntPtr.Zero)
				Marshal.GetDelegateForFunctionPointer<DeferredFillInDelegate> (info->DeferredFillIn) (info);

			string source = TakeString (info->Source);
			string description = TakeString (info->Description);
			string help = TakeString (info->HelpFile);

			int hr = info->SCode != 0 ? info->SCode : info->Code;
			Exception e = GetException (hr);
			if (e == null)
				e = new COMException (description, hr);
			else if (description != null)
				e.SetMessage (description);
			e.Source = source;
			if (help != null && info->HelpContext != 0)
				help += "#" + info->HelpContext.ToString (System.Globalization.CultureInfo.InvariantCulture);
			e.HelpLink = help;
			return e;
		}

		static string TakeString (IntPtr bstr)
		{
			if (bstr == IntPtr.Zero)
				return null;
			string s = Marshal.PtrToStringBSTR (bstr);
			Marshal.FreeBSTR (bstr);
			return s;
		}

		// A COM object can be enumerated if it has a DISPID_NEWENUM member.
		public static bool IsEnumerable (object target)
		{
			return target is IDispatchMethods && TryGetEnumerator (target) != null;
		}

		// Called by the runtime for IEnumerable.GetEnumerator on a COM object.
		static IEnumerator GetEnumerator (object target)
		{
			var native = target as INativeEnumerable;
			var e = native != null ? EnumeratorViewOfEnumVariant.Wrap (native.GetEnumerator ()) as IEnumerator : TryGetEnumerator (target);
			if (e == null)
				throw new InvalidCastException ();
			return e;
		}

		static IEnumerator TryGetEnumerator (object target)
		{
			try {
				return Invoke (GetDispatch (target), DISPID_NEWENUM, DISPATCH_METHOD | DISPATCH_PROPERTYGET, LOCALE_USER_DEFAULT, null, null, null, 0, false) as IEnumerator;
			} catch (TargetInvocationException) {
				return null;
			} catch (NotImplementedException) {
				return null;
			}
		}

		// The COM view of IEnumerable
		[ComImport]
		[Guid ("496B0ABE-CDEE-11d3-88E8-00902754C43A")]
		[InterfaceType (ComInterfaceType.InterfaceIsDual)]
		interface INativeEnumerable
		{
			[return: MarshalAs (UnmanagedType.IUnknown)]
			object GetEnumerator ();
		}
	}
}

namespace System.Runtime.InteropServices.CustomMarshalers
{
	// The managed view of a COM enumerator
	sealed unsafe class EnumeratorViewOfEnumVariant : IEnumerator
	{
		[ComImport]
		[Guid ("00020404-0000-0000-C000-000000000046")]
		[InterfaceType (ComInterfaceType.InterfaceIsIUnknown)]
		interface IEnumVariant
		{
			[PreserveSig]
			int Next (int count, Variant* items, int* fetched);
			[PreserveSig]
			int Skip (int count);
			[PreserveSig]
			int Reset ();
		}

		readonly IEnumVariant source;
		object current;

		EnumeratorViewOfEnumVariant (IEnumVariant source)
		{
			this.source = source;
		}

		public static object Wrap (object value)
		{
			var source = Marshal.IsComObject (value) ? value as IEnumVariant : null;
			return source != null ? new EnumeratorViewOfEnumVariant (source) : value;
		}

		public object Current {
			get { return current; }
		}

		public bool MoveNext ()
		{
			var item = new Variant ();
			int fetched = 0;
			int hr = source.Next (1, &item, &fetched);
			if (hr < 0)
				Marshal.ThrowExceptionForHR (hr);
			current = null;
			if (hr != 0 || fetched == 0)
				return false;
			try {
				current = item.GetValue ();
			} finally {
				Mono.Interop.ComDispatch.VariantClear (&item);
			}
			return true;
		}

		public void Reset ()
		{
			int hr = source.Reset ();
			if (hr < 0)
				Marshal.ThrowExceptionForHR (hr);
			current = null;
		}
	}
}
#endif
