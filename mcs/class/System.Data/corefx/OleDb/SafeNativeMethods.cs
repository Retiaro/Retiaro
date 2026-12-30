// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Runtime.InteropServices;
using System.Threading;

namespace System.Data
{
	// The functions of ../referencesource/System.Data/System/Data/Common/SafeNativeMethods.cs that System.Data.OleDb uses
	internal partial class SafeNativeMethods
	{
		[DllImport (ExternDll.Ole32)]
		internal static extern IntPtr CoTaskMemAlloc (IntPtr cb);

		[DllImport (ExternDll.Ole32)]
		internal static extern void CoTaskMemFree (IntPtr handle);

		[DllImport (ExternDll.Kernel32)]
		internal static extern int GetUserDefaultLCID ();

		[DllImport (ExternDll.Ole32, PreserveSig = false)]
		internal static extern void PropVariantClear (IntPtr pObject);

		[DllImport (ExternDll.Oleaut32, PreserveSig = false)]
		private static extern void SetErrorInfo (int dwReserved, IntPtr pIErrorInfo);

		[DllImport (ExternDll.Oleaut32, CharSet = CharSet.Unicode)]
		internal static extern IntPtr SysAllocStringLen (string src, int len);

		[DllImport (ExternDll.Oleaut32)]
		internal static extern void SysFreeString (IntPtr bstr);

		[DllImport (ExternDll.Oleaut32, PreserveSig = false)]
		internal static extern void VariantClear (IntPtr pObject);

		internal static void ZeroMemory (IntPtr ptr, IntPtr length)
		{
			ZeroMemory (ptr, length.ToInt32 ());
		}

		internal static unsafe IntPtr InterlockedExchangePointer (IntPtr lpAddress, IntPtr lpValue)
		{
			return Interlocked.Exchange (ref *(IntPtr*) lpAddress, lpValue);
		}

		internal static class Wrapper
		{
			internal static void ClearErrorInfo ()
			{
				SetErrorInfo (0, IntPtr.Zero);
			}
		}
	}
}
