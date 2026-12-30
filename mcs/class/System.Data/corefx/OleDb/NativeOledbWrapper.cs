// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Runtime.InteropServices;

namespace System.Data.OleDb
{
	// In .NET Framework, this class is written in C++.
	internal static unsafe class NativeOledbWrapper
	{
		const int XACTTC_SYNC_PHASETWO = 2;
		const string IID_ITransactionLocal = "0C733A5F-2A1C-11CE-ADE5-00AA0044773D";
		const string IID_IChapteredRowset = "0C733A93-2A1C-11CE-ADE5-00AA0044773D";

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int CommitDelegate (IntPtr transaction, int retaining, int grfTC, int grfRM);

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int AbortDelegate (IntPtr transaction, IntPtr reason, int retaining, int async);

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int ReleaseChapterDelegate (IntPtr rowset, IntPtr chapter, out int refCount);

		// VARIANT and PROPVARIANT have the same size: 8 bytes, then the size of two pointers
		internal static readonly int SizeOfPROPVARIANT = 8 + 2 * IntPtr.Size;

		static T GetMethod<T> (IntPtr obj, int slot) where T : class
		{
			IntPtr vtable = Marshal.ReadIntPtr (obj);
			return (T) (object) Marshal.GetDelegateForFunctionPointer (Marshal.ReadIntPtr (vtable, slot * IntPtr.Size), typeof (T));
		}

		// The handles hold the IUnknown of the object, not the interface that is needed here.
		static int QueryInterface (IntPtr unknown, string iid, out IntPtr obj)
		{
			Guid guid = new Guid (iid);
			return Marshal.QueryInterface (unknown, ref guid, out obj);
		}

		internal static int ITransactionCommit (IntPtr unknown)
		{
			IntPtr transaction;
			int hr = QueryInterface (unknown, IID_ITransactionLocal, out transaction);
			if (hr < 0)
				return hr;
			try {
				return GetMethod<CommitDelegate> (transaction, 3) (transaction, 0, XACTTC_SYNC_PHASETWO, 0);
			} finally {
				Marshal.Release (transaction);
			}
		}

		internal static int ITransactionAbort (IntPtr unknown)
		{
			IntPtr transaction;
			int hr = QueryInterface (unknown, IID_ITransactionLocal, out transaction);
			if (hr < 0)
				return hr;
			try {
				return GetMethod<AbortDelegate> (transaction, 4) (transaction, IntPtr.Zero, 0, 0);
			} finally {
				Marshal.Release (transaction);
			}
		}

		internal static int IChapteredRowsetReleaseChapter (IntPtr unknown, IntPtr chapter)
		{
			IntPtr rowset;
			int hr = QueryInterface (unknown, IID_IChapteredRowset, out rowset);
			if (hr < 0)
				return hr;
			try {
				int refCount;
				return GetMethod<ReleaseChapterDelegate> (rowset, 4) (rowset, chapter, out refCount);
			} finally {
				Marshal.Release (rowset);
			}
		}

		internal static bool MemoryCompare (IntPtr buf1, IntPtr buf2, int count)
		{
			byte* p1 = (byte*) buf1;
			byte* p2 = (byte*) buf2;
			for (int i = 0; i < count; i++) {
				if (p1 [i] != p2 [i])
					return true;
			}
			return false;
		}

		internal static void MemoryCopy (IntPtr dst, IntPtr src, int count)
		{
			Buffer.MemoryCopy ((void*) src, (void*) dst, count, count);
		}
	}
}
