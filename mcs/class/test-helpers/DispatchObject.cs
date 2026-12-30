//
// DispatchObject.cs - a COM object made of delegates, to test late-bound calls
//
// Authors:
//   Piery Garot <piery@garot.net>
//

using System;
using System.Runtime.InteropServices;

namespace MonoTests.Helpers
{
	// A COM object that only has IUnknown and IDispatch, and records the calls it gets.
	public class DispatchObject
	{
		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int QueryInterfaceDelegate (IntPtr self, ref Guid iid, out IntPtr result);
		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int RefDelegate (IntPtr self);
		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int GetTypeInfoCountDelegate (IntPtr self, out int count);
		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int GetTypeInfoDelegate (IntPtr self, int index, int lcid, IntPtr info);
		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int GetIDsOfNamesDelegate (IntPtr self, IntPtr iid, IntPtr names, int count, int lcid, IntPtr ids);
		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int InvokeDelegate (IntPtr self, int id, IntPtr iid, int lcid, short flags, IntPtr parameters, IntPtr result, IntPtr info, IntPtr argError);

		static readonly Guid IID_IUnknown = new Guid ("00000000-0000-0000-C000-000000000046");
		static readonly Guid IID_IDispatch = new Guid ("00020400-0000-0000-C000-000000000046");
		static readonly string[] names = { "", "Echo", "Prop", "ByRef", "Fail", "a", "b" };
		static readonly int VariantSize = 8 + 2 * IntPtr.Size;

		readonly Delegate[] methods;
		readonly IntPtr self;
		object prop;

		public int References = 1;
		public string Log = "";
		public readonly object Object;

		public DispatchObject ()
		{
			methods = new Delegate [] {
				new QueryInterfaceDelegate (QueryInterface),
				new RefDelegate (_ => ++References),
				new RefDelegate (_ => --References),
				new GetTypeInfoCountDelegate (GetTypeInfoCount),
				new GetTypeInfoDelegate ((_, index, lcid, info) => unchecked ((int) 0x80004001)),
				new GetIDsOfNamesDelegate (GetIDsOfNames),
				new InvokeDelegate (Invoke)
			};
			self = Marshal.AllocHGlobal (IntPtr.Size * (methods.Length + 1));
			Marshal.WriteIntPtr (self, self + IntPtr.Size);
			for (int i = 0; i < methods.Length; i++)
				Marshal.WriteIntPtr (self, IntPtr.Size * (i + 1), Marshal.GetFunctionPointerForDelegate (methods [i]));
			Object = Marshal.GetObjectForIUnknown (self);
		}

		public void Release ()
		{
			if (References > 1)
				Marshal.FinalReleaseComObject (Object);
			GC.KeepAlive (this);
		}

		public string TakeLog ()
		{
			string s = Log.Trim ();
			Log = "";
			return s;
		}

		int QueryInterface (IntPtr self, ref Guid iid, out IntPtr result)
		{
			result = IntPtr.Zero;
			if (iid != IID_IUnknown && iid != IID_IDispatch)
				return unchecked ((int) 0x80004002);
			result = self;
			References++;
			return 0;
		}

		int GetTypeInfoCount (IntPtr self, out int count)
		{
			count = 0;
			return 0;
		}

		int GetIDsOfNames (IntPtr self, IntPtr iid, IntPtr list, int count, int lcid, IntPtr ids)
		{
			int hr = 0;
			for (int i = 0; i < count; i++) {
				string name = Marshal.PtrToStringUni (Marshal.ReadIntPtr (list, i * IntPtr.Size));
				int id = Array.FindIndex (names, n => string.Equals (n, name, StringComparison.OrdinalIgnoreCase));
				if (id < 0)
					hr = unchecked ((int) 0x80020006);
				Marshal.WriteInt32 (ids, i * 4, i == 0 ? id : id - 5);
			}
			return hr;
		}

		int Invoke (IntPtr self, int id, IntPtr iid, int lcid, short flags, IntPtr parameters, IntPtr result, IntPtr info, IntPtr argError)
		{
			IntPtr args = Marshal.ReadIntPtr (parameters), named = Marshal.ReadIntPtr (parameters, IntPtr.Size);
			int count = Marshal.ReadInt32 (parameters, 2 * IntPtr.Size), namedCount = Marshal.ReadInt32 (parameters, 2 * IntPtr.Size + 4);

			Log += " " + id + ":" + flags.ToString ("x") + "(";
			for (int i = 0; i < count; i++) {
				if (i != 0)
					Log += ",";
				if (i < namedCount)
					Log += "[" + Marshal.ReadInt32 (named, i * 4) + "]";
				Log += Marshal.ReadInt16 (args, i * VariantSize).ToString ("x");
			}
			Log += ")" + (result == IntPtr.Zero ? "-" : "");

			switch (id) {
			case 0:
			case 1:
				if (result != IntPtr.Zero && count != 0)
					Marshal.GetNativeVariantForObject (Marshal.GetObjectForNativeVariant (args + (count - 1) * VariantSize), result);
				return 0;
			case 2:
				if ((flags & 12) != 0)
					prop = Marshal.GetObjectForNativeVariant (args);
				else if (result != IntPtr.Zero)
					Marshal.GetNativeVariantForObject (prop, result);
				return 0;
			case 3:
				if (Marshal.ReadInt16 (args) == 0x4003) {
					IntPtr value = Marshal.ReadIntPtr (args, 8);
					Marshal.WriteInt32 (value, Marshal.ReadInt32 (value) + 100);
				} else if (Marshal.ReadInt16 (args) == 0x400e) {
					IntPtr value = Marshal.ReadIntPtr (args, 8);
					Marshal.WriteInt64 (value, 0x10000);
					Marshal.WriteInt64 (value, 8, 25);
				}
				return 0;
			case 4:
				Marshal.WriteIntPtr (info, IntPtr.Size, Marshal.StringToBSTR ("The source"));
				Marshal.WriteIntPtr (info, 2 * IntPtr.Size, Marshal.StringToBSTR ("The text"));
				Marshal.WriteIntPtr (info, 3 * IntPtr.Size, Marshal.StringToBSTR ("help.chm"));
				Marshal.WriteInt32 (info, 4 * IntPtr.Size, 7);
				Marshal.WriteInt32 (info, IntPtr.Size == 8 ? 56 : 28, unchecked ((int) 0x800A0BAD));
				return unchecked ((int) 0x80020009);
			}
			return unchecked ((int) 0x80020003);
		}
	}
}
