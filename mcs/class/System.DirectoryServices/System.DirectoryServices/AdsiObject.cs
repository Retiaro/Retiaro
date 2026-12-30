//
// AdsiObject.cs: access to the objects of a native ADSI provider
//
// Mono only speaks LDAP. A path of another provider, such as WinNT://, is
// opened with ADSI, which the system may or may not offer.
//

using System.Runtime.InteropServices;

namespace System.DirectoryServices
{
	internal static class AdsiObject
	{
		const string WinNTPrefix = "WinNT:";
		const int ADS_SECURE_AUTHENTICATION = 1;
		const int E_ADS_PROPERTY_NOT_FOUND = unchecked ((int) 0x8000500D);
		const int DISP_E_EXCEPTION = unchecked ((int) 0x80020009);
		const int VariantSize = 24; // the 64-bit size, which is the larger one

		[ComImport]
		[Guid ("00020400-0000-0000-C000-000000000046")]
		[InterfaceType (ComInterfaceType.InterfaceIsIUnknown)]
		interface IDispatch
		{
			[PreserveSig] int GetTypeInfoCount (out int count);
			[PreserveSig] int GetTypeInfo (int index, int lcid, out IntPtr info);
			[PreserveSig] int GetIDsOfNames (ref Guid iid, ref IntPtr name, int count, int lcid, out int id);
			[PreserveSig] int Invoke (int id, ref Guid iid, int lcid, short flags, ref DispParams args, IntPtr result, ref ExcepInfo excep, IntPtr argError);
		}

		[StructLayout (LayoutKind.Sequential)]
		struct DispParams
		{
			public IntPtr Args;
			public IntPtr NamedArgs;
			public int ArgCount;
			public int NamedArgCount;
		}

		[StructLayout (LayoutKind.Sequential)]
		struct ExcepInfo
		{
			public short Code;
			public short Reserved;
			public IntPtr Source;
			public IntPtr Description;
			public IntPtr HelpFile;
			public int HelpContext;
			public IntPtr ReservedPointer;
			public IntPtr DeferredFillIn;
			public int SCode;
		}

		[ComImport]
		[Guid ("001677D0-FD16-11CE-ABC4-02608C9E7553")]
		[InterfaceType (ComInterfaceType.InterfaceIsDual)]
		interface IADsContainer
		{
			int Count { get; }
			object NewEnum { [return: MarshalAs (UnmanagedType.IUnknown)] get; }
			object Filter { [return: MarshalAs (UnmanagedType.Struct)] get; [param: MarshalAs (UnmanagedType.Struct)] set; }
			object Hints { [return: MarshalAs (UnmanagedType.Struct)] get; [param: MarshalAs (UnmanagedType.Struct)] set; }
			[return: MarshalAs (UnmanagedType.IDispatch)]
			object GetObject ([MarshalAs (UnmanagedType.BStr)] string className, [MarshalAs (UnmanagedType.BStr)] string relativeName);
			[return: MarshalAs (UnmanagedType.IDispatch)]
			object Create ([MarshalAs (UnmanagedType.BStr)] string className, [MarshalAs (UnmanagedType.BStr)] string relativeName);
			void Delete ([MarshalAs (UnmanagedType.BStr)] string className, [MarshalAs (UnmanagedType.BStr)] string relativeName);
		}

		[DllImport ("activeds.dll", CharSet = CharSet.Unicode)]
		static extern int ADsOpenObject (string path, string userName, string password, int flags, ref Guid iid, [MarshalAs (UnmanagedType.IDispatch)] out object obj);

		[DllImport ("oleaut32.dll")]
		static extern int VariantClear (IntPtr variant);

		internal static bool IsNativePath (string path)
		{
			return path != null && path.StartsWith (WinNTPrefix, StringComparison.OrdinalIgnoreCase);
		}

		static int TryOpen (string path, string userName, string password, AuthenticationTypes type, out object obj)
		{
			Guid iid = typeof (IDispatch).GUID;
			return ADsOpenObject (path, userName, password, (int) type | ADS_SECURE_AUTHENTICATION, ref iid, out obj);
		}

		internal static object Open (string path, string userName, string password, AuthenticationTypes type)
		{
			object obj;
			int hr = TryOpen (path, userName, password, type, out obj);
			if (hr < 0)
				throw new COMException (null, hr);
			return obj;
		}

		internal static bool Exists (string path)
		{
			object obj;
			int hr = TryOpen (path, null, null, AuthenticationTypes.None, out obj);
			if (hr >= 0)
				return true;
			if (IsNotFound (hr))
				return false;
			throw new COMException (null, hr);
		}

		static bool IsNotFound (int hr)
		{
			switch (unchecked ((uint) hr)) {
			case 0x80072030: // ERROR_DS_NO_SUCH_OBJECT
			case 0x80070003: // ERROR_PATH_NOT_FOUND
			case 0x800708AC: // NERR_GroupNotFound
				return true;
			}
			return false;
		}

		internal static object GetChild (object container, string className, string name)
		{
			return ((IADsContainer) container).GetObject (className, name);
		}

		internal static object CreateChild (object container, string className, string name)
		{
			return ((IADsContainer) container).Create (className, name);
		}

		internal static void DeleteChild (object container, string className, string name)
		{
			((IADsContainer) container).Delete (className, name);
		}

		internal static object GetValue (object obj, string name)
		{
			return Invoke (obj, name, 2 /* DISPATCH_PROPERTYGET */, null, false);
		}

		internal static object Call (object obj, string name, params object [] args)
		{
			return Invoke (obj, name, 1 /* DISPATCH_METHOD */, args, false);
		}

		// DirectoryEntry.Invoke: the failure of the method itself is wrapped, an unknown name is not
		internal static object InvokeMethod (object obj, string name, object [] args)
		{
			return Invoke (obj, name, 1 /* DISPATCH_METHOD */, args, true);
		}

		// The values of a directory attribute, or null when the object does not have it
		internal static object [] GetAttribute (object obj, string name)
		{
			object value;
			try {
				value = Call (obj, "Get", name);
			} catch (COMException e) {
				if (e.ErrorCode == E_ADS_PROPERTY_NOT_FOUND)
					return null;
				throw;
			}
			return value as object [] ?? new object [] { value };
		}

		static object Invoke (object obj, string name, short flags, object [] args, bool wrap)
		{
			IDispatch dispatch = (IDispatch) obj;
			Guid iid = Guid.Empty;
			int id, hr;
			int count = args == null ? 0 : args.Length;

			IntPtr nativeName = Marshal.StringToCoTaskMemUni (name);
			try {
				hr = dispatch.GetIDsOfNames (ref iid, ref nativeName, 1, 0, out id);
			} finally {
				Marshal.FreeCoTaskMem (nativeName);
			}
			if (hr < 0)
				throw new COMException (null, hr);

			// The result, then the arguments from the last to the first
			IntPtr block = Marshal.AllocCoTaskMem (VariantSize * (count + 1));
			int filled = 0;
			int step = IntPtr.Size == 8 ? 24 : 16;
			try {
				for (int i = 0; i <= count; i++)
					Marshal.WriteInt16 (block, i * step, 0);
				for (; filled < count; filled++)
					Marshal.GetNativeVariantForObject (args [count - 1 - filled], IntPtr.Add (block, (filled + 1) * step));

				DispParams parameters = new DispParams ();
				parameters.Args = count == 0 ? IntPtr.Zero : IntPtr.Add (block, step);
				parameters.ArgCount = count;

				ExcepInfo excep = new ExcepInfo ();
				hr = dispatch.Invoke (id, ref iid, 0, flags, ref parameters, block, ref excep, IntPtr.Zero);
				if (hr == DISP_E_EXCEPTION) {
					if (excep.SCode < 0)
						hr = excep.SCode;
					Marshal.FreeBSTR (excep.Source);
					Marshal.FreeBSTR (excep.Description);
					Marshal.FreeBSTR (excep.HelpFile);
				}
				if (hr < 0) {
					COMException error = new COMException (null, hr);
					if (wrap)
						throw new System.Reflection.TargetInvocationException (error);
					throw error;
				}
				return Marshal.GetObjectForNativeVariant (block);
			} finally {
				for (int i = 0; i <= count; i++)
					VariantClear (IntPtr.Add (block, i * step));
				Marshal.FreeCoTaskMem (block);
			}
		}
	}
}
