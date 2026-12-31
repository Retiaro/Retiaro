//
// System.Runtime.InteropServices.Marshal Test Cases
//
// Authors:
// 	Gonzalo Paniagua Javier (gonzalo@ximian.com)
//	Sebastien Pouliot  <sebastien@ximian.com>
//
// Copyright (C) 2004-2007 Novell, Inc (http://www.novell.com)
//
using NUnit.Framework;
using System;
using System.IO;
using System.Reflection;
#if !MOBILE
using System.Reflection.Emit;
#endif
using System.Runtime.InteropServices;
using System.Security;
using System.Text;

namespace MonoTests.System.Runtime.InteropServices
{
	[TestFixture]
	public class MarshalTest
	{
		[StructLayout (LayoutKind.Sequential)]
		class ClsSequential {
			public int field;
		}

		public class ClsNoLayout {
			public int field;
		}

		[StructLayout (LayoutKind.Explicit)]
		class ClsExplicit {
			[FieldOffset (0)] public int field;
		}

		[StructLayout (LayoutKind.Sequential)]
		struct StrSequential {
			public int field;
		}

		struct StrNoLayout {
			public int field;
		}

		[StructLayout (LayoutKind.Explicit)]
		struct StrExplicit {
			[FieldOffset (0)] public int field;
		}

		[Test]
		public void SizeOf_Class_LayoutSequential ()
		{
			Marshal.SizeOf (typeof (ClsSequential));
		}

		[Test]
		public void SizeOf_Class_LayoutNotSet ()
		{
			try {
				Marshal.SizeOf (typeof (ClsNoLayout));
				Assert.Fail ("#1");
			} catch (ArgumentException ex) {
				// Type '...MarshalTest+ClsNoLayout' cannot be
				// marshaled as an unmanaged structure; no
				// meaningful size or offset can be computed
				Assert.AreEqual (typeof (ArgumentException), ex.GetType (), "#2");
				Assert.IsNull (ex.InnerException, "#3");
				Assert.IsNotNull (ex.Message, "#4");
			}
		}

		[Test]
		public void SizeOf_Class_LayoutExplicit ()
		{
			Marshal.SizeOf (typeof (ClsExplicit));
		}

		[Test]
		public void SizeOf_Struct_LayoutSequential ()
		{
			Marshal.SizeOf (typeof (StrSequential));
		}

		[Test]
		public void SizeOf_Struct_LayoutNotSet ()
		{
			Marshal.SizeOf (typeof (StrNoLayout));
		}

		[Test]
		public void SizeOf_Struct_LayoutExplicit ()
		{
			Marshal.SizeOf (typeof (StrExplicit));
		}

		[Test]
		public void SizeOf_Array ()
		{
			try {
				Marshal.SizeOf (typeof (string []));
				Assert.Fail ("#1");
			} catch (ArgumentException ex) {
				// Type 'System.String[]' cannot be marshaled
				// as an unmanaged structure; no meaningful
				// size or offset can be computed
				Assert.AreEqual (typeof (ArgumentException), ex.GetType (), "#2");
				Assert.IsNull (ex.InnerException, "#3");
				Assert.IsNotNull (ex.Message, "#4");
			}
		}

		[Test]
		public unsafe void Sizeof_Pointer ()
		{
			int size = Marshal.SizeOf (typeof (char*));
			Assert.IsTrue (size == 4 || size == 8);
		}

		[Test]
		public unsafe void Sizeof_Void ()
		{
			int size = Marshal.SizeOf (typeof (void));
			Assert.AreEqual (1, size);
		}

		[Test]
		public void PtrToStringWithNull ()
		{
			Assert.IsNull (Marshal.PtrToStringAnsi (IntPtr.Zero), "A");
			Assert.IsNull (Marshal.PtrToStringUni (IntPtr.Zero), "C");
		}

		[Test]
		public void PtrToStringAnsi_Ptr_Zero ()
		{
			try {
				Marshal.PtrToStringAnsi (IntPtr.Zero, 0);
				Assert.Fail ("#1");
			} catch (ArgumentNullException ex) {
				Assert.AreEqual (typeof (ArgumentNullException), ex.GetType (), "#2");
				Assert.IsNull (ex.InnerException, "#3");
				Assert.IsNotNull (ex.Message, "#4");
				Assert.AreEqual ("ptr", ex.ParamName, "#5");
			}
		}

		[Test]
		public void PtrToStringWithUni_Ptr_Zero ()
		{
			try {
				Marshal.PtrToStringUni (IntPtr.Zero, 0);
				Assert.Fail ("#1");
			} catch (ArgumentNullException ex) {
				Assert.AreEqual (typeof (ArgumentNullException), ex.GetType (), "#2");
				Assert.IsNull (ex.InnerException, "#3");
				Assert.IsNotNull (ex.Message, "#4");
				Assert.AreEqual ("ptr", ex.ParamName, "#5");
			}
		}

		readonly String[] TestStrings = new String[] {
			"", //Empty String
			"Test String",
			"A", //Single character string
			"This is a very long string as it repeats itself. " +
			"This is a very long string as it repeats itself. " +
			"This is a very long string as it repeats itself. " +
			"This is a very long string as it repeats itself. " +
			"This is a very long string as it repeats itself. " +
			"This is a very long string as it repeats itself. " +
			"This is a very long string as it repeats itself. " +
			"This is a very long string as it repeats itself. " +
			"This is a very long string as it repeats itself. " +
			"This is a very long string as it repeats itself. " +
			"This is a very long string as it repeats itself. " +
			"This is a very long string as it repeats itself. " +
			"This is a very long string as it repeats itself.",
			"This \n is \n a \n multiline \n string",
			"This \0 is \0 a \0 string \0 with \0 nulls",
			"\0string",
			"string\0",
			"\0\0\0\0\0\0\0\0"
		};

		[Test]
		public unsafe void PtrToStringUTF8_Test ()
		{
			int i = 0; 
			foreach (String srcString in TestStrings)
			{
				i++;
				// we assume string null terminated
				if (srcString.Contains("\0"))
					continue;

				IntPtr ptrString = Marshal.StringToCoTaskMemUTF8(srcString);
				string retString = Marshal.PtrToStringUTF8(ptrString);

				Assert.AreEqual (srcString, retString, "#" + i);
				if (srcString.Length > 0)
				{
					string retString2 = Marshal.PtrToStringUTF8(ptrString, srcString.Length - 1);
					Assert.AreEqual (srcString.Substring(0, srcString.Length - 1), retString2, "#s" + i);
				}
				Marshal.ZeroFreeCoTaskMemUTF8 (ptrString);
			}			
		}
		
		[Test]
		public unsafe void UnsafeAddrOfPinnedArrayElement ()
		{
			short[] sarr = new short [5];
			sarr [2] = 3;

			IntPtr ptr = Marshal.UnsafeAddrOfPinnedArrayElement (sarr, 2);
			Assert.AreEqual (3, *(short*) ptr.ToPointer ());
		}

		[Test]
		public void AllocHGlobalZeroSize ()
		{
			IntPtr ptr = Marshal.AllocHGlobal (0);
			Assert.IsTrue (ptr != IntPtr.Zero);
			Marshal.FreeHGlobal (ptr);
		}

		[Test]
		public void AllocCoTaskMemZeroSize ()
		{
			IntPtr ptr = Marshal.AllocCoTaskMem (0);
			Assert.IsTrue (ptr != IntPtr.Zero);
			Marshal.FreeCoTaskMem (ptr);
		}

		public struct Foo {
			public int a;
			public static int b;
			public long c;
			public static char d;
			public int e;
		}

		[Test]
		public void OffsetOf_FieldName_Static ()
		{
			try {
				Marshal.OffsetOf (typeof (Foo), "b");
				Assert.Fail ("#1");
			} catch (ArgumentException ex) {
				// Field passed in is not a marshaled member of
				// the type '...MarshalTest+Foo'
				Assert.AreEqual (typeof (ArgumentException), ex.GetType (), "#2");
				Assert.IsNull (ex.InnerException, "#3");
				Assert.IsNotNull (ex.Message, "#4");
				Assert.AreEqual ("fieldName", ex.ParamName, "#5");
			}
		}
#if !MOBILE
		[Test]
		public void GetHINSTANCE ()
		{
			if (RunningOnMono)
				Assert.Ignore ("GetHINSTANCE only applies to .NET on Windows.");

			Assembly a;
			IntPtr hinstance;
			StringBuilder fileName;

			fileName = new StringBuilder (255);
			a = Assembly.GetExecutingAssembly ();
			hinstance = Marshal.GetHINSTANCE (a.GetModules () [0]);
			Assert.IsTrue (GetModuleFileName (hinstance, fileName,
				fileName.Capacity) > 0, "#A1");
			Assert.AreEqual (a.Location, fileName.ToString (), "#A2");

			fileName.Length = 0;
			a = typeof (int).Assembly;
			hinstance = Marshal.GetHINSTANCE (a.GetModules () [0]);
			Assert.IsTrue (GetModuleFileName (hinstance, fileName,
				fileName.Capacity) > 0, "#B1");
			Assert.IsTrue (File.Exists (fileName.ToString ()), "#B3");
			Assert.AreEqual ("mscorlib.dll", Path.GetFileName (fileName.ToString ()), "#B4");
		}

		[Test]
		public void GetHINSTANCE_Module_Dynamic ()
		{
			AssemblyName aname = new AssemblyName ();
			aname.Name = "foo";

			AssemblyBuilder ab = AppDomain.CurrentDomain.DefineDynamicAssembly (
				aname, AssemblyBuilderAccess.Save,
				Path.GetTempPath ());
			ModuleBuilder mb = ab.DefineDynamicModule ("foo.dll", false);

			IntPtr hinstance = Marshal.GetHINSTANCE (mb);
			Assert.AreEqual (-1, hinstance.ToInt32 ());
		}

		[Test]
		public void GetHINSTANCE_Module_Null ()
		{
			try {
				Marshal.GetHINSTANCE ((Module) null);
				Assert.Fail ("#1");
			} catch (ArgumentNullException ex) {
				Assert.AreEqual (typeof (ArgumentNullException), ex.GetType (), "#2");
				Assert.IsNull (ex.InnerException, "#3");
				Assert.IsNotNull (ex.Message, "#4");
				Assert.AreEqual ("m", ex.ParamName, "#5");
			}
		}

		[DllImport ("kernel32.dll", SetLastError = true)]
		static extern void SetLastError (int dwErrCode);

		[Test]
		public void GetHRForLastWin32Error ()
		{
			if (RunningOnUnix)
				Assert.Ignore ("GetHRForLastWin32Error only applies to Windows.");

			const int ERROR_SHARING_VIOLATION = unchecked ((int) 0x80070020);

			SetLastError (ERROR_SHARING_VIOLATION);
			Assert.AreEqual (ERROR_SHARING_VIOLATION, Marshal.GetHRForLastWin32Error());
		}
#endif

		[Test]
		public void GetHRForException ()
		{
			Assert.AreEqual (0, Marshal.GetHRForException (null));
			Assert.IsTrue (Marshal.GetHRForException (new Exception ()) < 0);
			Assert.AreEqual (12345, Marshal.GetHRForException (new IOException ("test message", 12345)));
		}

		[Test] // bug #319009
		public void StringToHGlobalUni ()
		{
			IntPtr handle = Marshal.StringToHGlobalUni ("unicode data");
			string s = Marshal.PtrToStringUni (handle);
			Assert.AreEqual (12, s.Length, "#1");

			handle = Marshal.StringToHGlobalUni ("unicode data string");
			s = Marshal.PtrToStringUni (handle);
			Assert.AreEqual (19, s.Length, "#2");
		}

		[Test]
		public void ReadIntByte ()
		{
			IntPtr ptr = Marshal.AllocHGlobal (4);
			try {
				Marshal.WriteByte (ptr, 0, 0x1);
				Marshal.WriteByte (ptr, 1, 0x2);
				Assert.AreEqual (0x1, Marshal.ReadByte (ptr));
				Assert.AreEqual (0x1, Marshal.ReadByte (ptr, 0));
				Assert.AreEqual (0x2, Marshal.ReadByte (ptr, 1));
			} finally {
				Marshal.FreeHGlobal (ptr);
			}
		}

		[Test]
		public void ReadInt16 ()
		{
			IntPtr ptr = Marshal.AllocHGlobal (64);
			try {
				Marshal.WriteInt16 (ptr, 0, 0x1234);
				Marshal.WriteInt16 (ptr, 2, 0x4567);
				Marshal.WriteInt16 (ptr, 5, 0x4567);
				Assert.AreEqual (0x1234, Marshal.ReadInt16 (ptr));
				Assert.AreEqual (0x1234, Marshal.ReadInt16 (ptr, 0));
				Assert.AreEqual (0x4567, Marshal.ReadInt16 (ptr, 2));
				Assert.AreEqual (0x4567, Marshal.ReadInt16 ((ptr + 5)));
				Assert.AreEqual (0x4567, Marshal.ReadInt16 (ptr, 5));
			} finally {
				Marshal.FreeHGlobal (ptr);
			}
		}

		[Test]
		public void ReadInt32 ()
		{
			IntPtr ptr = Marshal.AllocHGlobal (64);
			try {
				Marshal.WriteInt32 (ptr, 0, 0x12345678);
				Marshal.WriteInt32 (ptr, 4, 0x77654321);
				Marshal.WriteInt32 (ptr, 10, 0x77654321);
				Assert.AreEqual (0x12345678, Marshal.ReadInt32 (ptr));
				Assert.AreEqual (0x12345678, Marshal.ReadInt32 (ptr, 0));
				Assert.AreEqual (0x77654321, Marshal.ReadInt32 (ptr, 4));
				Assert.AreEqual (0x77654321, Marshal.ReadInt32 ((ptr + 10)));
				Assert.AreEqual (0x77654321, Marshal.ReadInt32 (ptr, 10));
			} finally {
				Marshal.FreeHGlobal (ptr);
			}
		}

		[Test]
		public void ReadInt32_Endian ()
		{
			IntPtr ptr = Marshal.AllocHGlobal (4);
			try {
				Marshal.WriteByte (ptr, 0, 0x01);
				Marshal.WriteByte (ptr, 1, 0x02);
				Marshal.WriteByte (ptr, 2, 0x03);
				Marshal.WriteByte (ptr, 3, 0x04);
				// Marshal MUST use the native CPU data
				if (BitConverter.IsLittleEndian){
					Assert.AreEqual (0x04030201, Marshal.ReadInt32 (ptr), "ReadInt32");
				} else {
					Assert.AreEqual (0x01020304, Marshal.ReadInt32 (ptr), "ReadInt32");
				}
			} finally {
				Marshal.FreeHGlobal (ptr);
			}
		}

		[Test]
		public void ReadInt64 ()
		{
			IntPtr ptr = Marshal.AllocHGlobal (16);
			try {
				Marshal.WriteInt64 (ptr, 0, 0x12345678ABCDEFL);
				Marshal.WriteInt64 (ptr, 8, 0x87654321ABCDEFL);
				Assert.AreEqual (0x12345678ABCDEFL, Marshal.ReadInt64 (ptr));
				Assert.AreEqual (0x12345678ABCDEFL, Marshal.ReadInt64 (ptr, 0));
				Assert.AreEqual (0x87654321ABCDEFL, Marshal.ReadInt64 (ptr, 8));
			} finally {
				Marshal.FreeHGlobal (ptr);
			}
		}

		[Test]
		public void BSTR_Roundtrip ()
		{
			string s = "mono";
			IntPtr ptr = Marshal.StringToBSTR (s);
			string s2 = Marshal.PtrToStringBSTR (ptr);
			Assert.AreEqual (s, s2, "string");
		}

		[Test]
		public void StringToBSTRWithNullValues ()
		{
			int size = 128;
			string s = String.Empty.PadLeft (size, '\0');
			Assert.AreEqual (size, s.Length, "Length-1");

			IntPtr ptr = Marshal.StringToBSTR (s);
			try {
				for (int i = 0; i < size; i += 4)
					Marshal.WriteInt32 (ptr, i, 0);

				string s2 = Marshal.PtrToStringBSTR (ptr);
				Assert.AreEqual (128, s2.Length, "Length-2");
			} finally {
				Marshal.FreeBSTR (ptr);
			}
		}

		[Test]
		public void PtrToStringBSTRNull ()
		{
			try {
				Marshal.PtrToStringBSTR (IntPtr.Zero);
				Assert.Fail ("#1");
			} catch (ArgumentNullException ex) {
				Assert.AreEqual (typeof (ArgumentNullException), ex.GetType (), "#2");
				Assert.IsNull (ex.InnerException, "#3");
				Assert.IsNotNull (ex.Message, "#4");
				Assert.AreEqual ("ptr", ex.ParamName, "#5");
			}
		}

		[Test]
		public void StringToHGlobalAnsiWithNullValues ()
		{
			int size = 128;
			string s = String.Empty.PadLeft (size, '\0');
			Assert.AreEqual (size, s.Length, "Length-1");

			IntPtr ptr = Marshal.StringToHGlobalAnsi (s);
			try {
				for (int i = 0; i < size; i += 4)
					Marshal.WriteInt32 (ptr, i, 0);

				string s2 = Marshal.PtrToStringAnsi (ptr);
				Assert.AreEqual (0, s2.Length, "Length-2");
			} finally {
				Marshal.FreeHGlobal (ptr);
			}
		}

		[Test]
		public void StringToHGlobalAutoWithNullValues ()
		{
			int size = 128;
			string s = String.Empty.PadLeft (size, '\0');
			Assert.AreEqual (size, s.Length, "Length-1");

			IntPtr ptr = Marshal.StringToHGlobalAuto (s);
			try {
				for (int i = 0; i < size; i += 4)
					Marshal.WriteInt32 (ptr, i, 0);

				string s2 = Marshal.PtrToStringAuto (ptr);
				Assert.AreEqual (0, s2.Length, "Length-2");
			} finally {
				Marshal.FreeHGlobal (ptr);
			}
		}

		[Test]
		public void StringToHGlobalUniWithNullValues ()
		{
			int size = 128;
			string s = String.Empty.PadLeft (size, '\0');
			Assert.AreEqual (size, s.Length, "Length-1");

			IntPtr ptr = Marshal.StringToHGlobalUni (s);
			try {
				for (int i = 0; i < size; i += 4)
					Marshal.WriteInt32 (ptr, i, 0);

				string s2 = Marshal.PtrToStringUni (ptr);
				Assert.AreEqual (0, s2.Length, "Length-2");
			} finally {
				Marshal.FreeHGlobal (ptr);
			}
		}

		[Test]
		public void StringToCoTaskMemAnsiWithNullValues ()
		{
			int size = 128;
			string s = String.Empty.PadLeft (size, '\0');
			Assert.AreEqual (size, s.Length, "Length-1");

			IntPtr ptr = Marshal.StringToCoTaskMemAnsi (s);
			try {
				for (int i = 0; i < size; i += 4)
					Marshal.WriteInt32 (ptr, i, 0);

				string s2 = Marshal.PtrToStringAnsi (ptr);
				Assert.AreEqual (0, s2.Length, "Length-2");
			} finally {
				Marshal.FreeCoTaskMem (ptr);
			}
		}

		[Test]
		public void StringToCoTaskMemAutoWithNullValues ()
		{
			int size = 128;
			string s = String.Empty.PadLeft (size, '\0');
			Assert.AreEqual (size, s.Length, "Length-1");

			IntPtr ptr = Marshal.StringToCoTaskMemAuto (s);
			try {
				for (int i = 0; i < size; i += 4)
					Marshal.WriteInt32 (ptr, i, 0);

				string s2 = Marshal.PtrToStringAuto (ptr);
				Assert.AreEqual (0, s2.Length, "Length-2");
			} finally {
				Marshal.FreeCoTaskMem (ptr);
			}
		}

		[Test]
		public void StringToCoTaskMemUniWithNullValues ()
		{
			int size = 128;
			string s = String.Empty.PadLeft (size, '\0');
			Assert.AreEqual (size, s.Length, "Length-1");

			IntPtr ptr = Marshal.StringToCoTaskMemUni (s);
			try {
				for (int i = 0; i < size; i += 4)
					Marshal.WriteInt32 (ptr, i, 0);

				string s2 = Marshal.PtrToStringUni (ptr);
				Assert.AreEqual (0, s2.Length, "Length-2");
			} finally {
				Marshal.FreeCoTaskMem (ptr);
			}
		}
		private const string NotSupported = "Not supported before Windows 2000 Service Pack 3";
		private static char[] PlainText = new char[] { 'a', 'b', 'c' };
		private static byte[] AsciiPlainText = new byte[] { (byte) 'a', (byte) 'b', (byte) 'c' };

		private unsafe SecureString GetSecureString ()
		{
			fixed (char* p = &PlainText[0]) {
				return new SecureString (p, PlainText.Length);
			}
		}

		[Test]
		public void SecureStringToBSTR_Null ()
		{
			try {
				Marshal.SecureStringToBSTR (null);
				Assert.Fail ("#1");
			} catch (ArgumentNullException ex) {
				Assert.AreEqual (typeof (ArgumentNullException), ex.GetType (), "#2");
				Assert.IsNull (ex.InnerException, "#3");
				Assert.IsNotNull (ex.Message, "#4");
				Assert.AreEqual ("s", ex.ParamName, "#5");
			}
		}

		[Test]
		public void SecureStringToBSTR ()
		{
			try {
				SecureString ss = GetSecureString ();
				IntPtr p = Marshal.SecureStringToBSTR (ss);

				char[] decrypted = new char[ss.Length];
				Marshal.Copy (p, decrypted, 0, decrypted.Length);
				Assert.AreEqual (PlainText, decrypted, "Decrypted");

				Marshal.ZeroFreeBSTR (p);
			} catch (NotSupportedException) {
				Assert.Ignore (NotSupported);
			}
		}

		[Test]
		public void SecureStringToCoTaskMemAnsi_Null ()
		{
			try {
				Marshal.SecureStringToCoTaskMemAnsi (null);
				Assert.Fail ("#1");
			} catch (ArgumentNullException ex) {
				Assert.AreEqual (typeof (ArgumentNullException), ex.GetType (), "#2");
				Assert.IsNull (ex.InnerException, "#3");
				Assert.IsNotNull (ex.Message, "#4");
				Assert.AreEqual ("s", ex.ParamName, "#5");
			}
		}

		[Test]
		public void SecureStringToCoTaskMemAnsi ()
		{
			try {
				SecureString ss = GetSecureString ();
				IntPtr p = Marshal.SecureStringToCoTaskMemAnsi (ss);

				byte[] decrypted = new byte[ss.Length];
				Marshal.Copy (p, decrypted, 0, decrypted.Length);
				Assert.AreEqual (AsciiPlainText, decrypted, "Decrypted");

				Marshal.ZeroFreeCoTaskMemAnsi (p);
			} catch (NotSupportedException) {
				Assert.Ignore (NotSupported);
			}
		}

		[Test]
		public void SecureStringToCoTaskMemUnicode_Null ()
		{
			try {
				Marshal.SecureStringToCoTaskMemUnicode (null);
				Assert.Fail ("#1");
			} catch (ArgumentNullException ex) {
				Assert.AreEqual (typeof (ArgumentNullException), ex.GetType (), "#2");
				Assert.IsNull (ex.InnerException, "#3");
				Assert.IsNotNull (ex.Message, "#4");
				Assert.AreEqual ("s", ex.ParamName, "#5");
			}
		}

		[Test]
		public void SecureStringToCoTaskMemUnicode ()
		{
			try {
				SecureString ss = GetSecureString ();
				IntPtr p = Marshal.SecureStringToCoTaskMemUnicode (ss);

				char[] decrypted = new char[ss.Length];
				Marshal.Copy (p, decrypted, 0, decrypted.Length);
				Assert.AreEqual (PlainText, decrypted, "Decrypted");

				Marshal.ZeroFreeCoTaskMemUnicode (p);
			} catch (NotSupportedException) {
				Assert.Ignore (NotSupported);
			}
		}

		[Test]
		public void SecureStringToGlobalAllocAnsi_Null ()
		{
			try {
				Marshal.SecureStringToGlobalAllocAnsi (null);
				Assert.Fail ("#1");
			} catch (ArgumentNullException ex) {
				Assert.AreEqual (typeof (ArgumentNullException), ex.GetType (), "#2");
				Assert.IsNull (ex.InnerException, "#3");
				Assert.IsNotNull (ex.Message, "#4");
				Assert.AreEqual ("s", ex.ParamName, "#5");
			}
		}

		[Test]
		public void SecureStringToGlobalAllocAnsi ()
		{
			try {
				SecureString ss = GetSecureString ();
				IntPtr p = Marshal.SecureStringToGlobalAllocAnsi (ss);

				byte[] decrypted = new byte[ss.Length];
				Marshal.Copy (p, decrypted, 0, decrypted.Length);
				Assert.AreEqual (AsciiPlainText, decrypted, "Decrypted");

				Marshal.ZeroFreeGlobalAllocAnsi (p);
			} catch (NotSupportedException) {
				Assert.Ignore (NotSupported);
			}
		}

		[Test]
		public void SecureStringToGlobalAllocUnicode_Null ()
		{
			try {
				Marshal.SecureStringToGlobalAllocUnicode (null);
				Assert.Fail ("#1");
			} catch (ArgumentNullException ex) {
				Assert.AreEqual (typeof (ArgumentNullException), ex.GetType (), "#2");
				Assert.IsNull (ex.InnerException, "#3");
				Assert.IsNotNull (ex.Message, "#4");
				Assert.AreEqual ("s", ex.ParamName, "#5");
			}
		}

		[Test]
		public void SecureStringToGlobalAllocUnicode ()
		{
			try {
				SecureString ss = GetSecureString ();
				IntPtr p = Marshal.SecureStringToGlobalAllocUnicode (ss);

				char[] decrypted = new char[ss.Length];
				Marshal.Copy (p, decrypted, 0, decrypted.Length);
				Assert.AreEqual (PlainText, decrypted, "Decrypted");

				Marshal.ZeroFreeGlobalAllocUnicode (p);
			} catch (NotSupportedException) {
				Assert.Ignore (NotSupported);
			}
		}

#if !MOBILE
		[Test]
		public void TestGetComSlotForMethodInfo ()
		{
			Assert.AreEqual (7, Marshal.GetComSlotForMethodInfo(typeof(ITestDefault).GetMethod("DoNothing")));
			Assert.AreEqual (7, Marshal.GetComSlotForMethodInfo(typeof(ITestDual).GetMethod("DoNothing")));
			Assert.AreEqual (7, Marshal.GetComSlotForMethodInfo (typeof(ITestDefault).GetMethod ("DoNothing")));
			Assert.AreEqual (3, Marshal.GetComSlotForMethodInfo (typeof(ITestUnknown).GetMethod ("DoNothing")));

			for (int i = 0; i < 10; i++)
				Assert.AreEqual (7+i, Marshal.GetComSlotForMethodInfo(typeof(ITestInterface).GetMethod ("Method"+i.ToString())));
		}

		[Test]
		public void TestGetComSlotForMethod_Method_Null ()
		{
			try {
				Marshal.GetComSlotForMethodInfo (null);
				Assert.Fail ("#1");
			} catch (ArgumentNullException ex) {
				Assert.AreEqual (typeof (ArgumentNullException), ex.GetType (), "#2");
				Assert.IsNull (ex.InnerException, "#3");
				Assert.IsNotNull (ex.Message, "#4");
				Assert.AreEqual ("m", ex.ParamName, "#5");
			}
		}

		[Test]
		public void TestGetComSlotForMethodInfo_Method_NotOnInterface ()
		{
			MethodInfo m = typeof(TestCoClass).GetMethod ("DoNothing");
			try {
				Marshal.GetComSlotForMethodInfo (m);
				Assert.Fail ("#1");
			} catch (ArgumentException ex) {
				// The MemberInfo must be an interface method
				Assert.AreEqual (typeof (ArgumentException), ex.GetType (), "#2");
				Assert.IsNull (ex.InnerException, "#3");
				Assert.IsNotNull (ex.Message, "#4");
				Assert.AreEqual ("m", ex.ParamName, "#5");
			}
		}
#endif
		[Test]
		public void TestPtrToStringAuto ()
		{
			string input = Guid.NewGuid ().ToString ();
			string output;
			string output2;
			int len = 4;
			IntPtr ptr;

			if (Environment.OSVersion.Platform == PlatformID.Win32NT) {
				// Auto -> Uni
				ptr = Marshal.StringToHGlobalAuto (input);
				output = Marshal.PtrToStringUni (ptr);
				output2 = Marshal.PtrToStringUni (ptr, len);
			} else {
				// Auto -> Ansi
				ptr = Marshal.StringToHGlobalAuto (input);
				output = Marshal.PtrToStringAnsi (ptr);
				output2 = Marshal.PtrToStringAnsi (ptr, len);
			}

			try {
				Assert.AreEqual (input, output, "#1");
				Assert.AreEqual (input.Substring (0, len), output2, "#2");
			} finally {
				Marshal.FreeHGlobal (ptr);
			}
		}
#if !MOBILE
		[Test]
		public void TestGenerateProgIdForType()
		{
			string output;
			
			output = Marshal.GenerateProgIdForType(typeof(TestCoClass));
			Assert.AreEqual ("MonoTests.System.Runtime.InteropServices.TestCoClass", output, "#1");
			
			output = Marshal.GenerateProgIdForType(typeof(TestCoClassWithProgId));
			Assert.AreEqual ("CoClassWithProgId", output, "#2");
		}
#endif
		[Test]
		public void TestGlobalAlloc ()
		{
			IntPtr mem = Marshal.AllocHGlobal (100);
			mem = Marshal.ReAllocHGlobal (mem, (IntPtr) 1000000);
			Marshal.FreeHGlobal (mem);
		}
		
		[Test]
		public void FreeHGlobal ()
		{
			// clear user doubts on assistly #6749
			for (int i = 0; i < 1024; i++) {
				IntPtr p = Marshal.AllocHGlobal (1024 * 1024);
				Assert.AreNotEqual (IntPtr.Zero, p, i.ToString ());
				Marshal.FreeHGlobal (p);
			}
		}

		[StructLayout (LayoutKind.Sequential)]
		public struct SimpleStruct2 {
			public int a;
			public int b;
		}

		[Test]
		public void PtrToStructureNull ()
		{
			Assert.IsNull (Marshal.PtrToStructure (IntPtr.Zero, typeof (SimpleStruct2)));
		}
		
		[Test]
		public void TestGetExceptionForHR ()
		{
			const int E_OUTOFMEMORY = unchecked ((int) 0x8007000E);
			const int E_INVALIDARG = unchecked ((int) 0X80070057);
			const int ERROR_SHARING_VIOLATION = unchecked ((int) 0x80070020);

			Exception ex = Marshal.GetExceptionForHR (E_OUTOFMEMORY);
			Assert.AreEqual (typeof (OutOfMemoryException), ex.GetType (), "E_OUTOFMEMORY");

			ex = Marshal.GetExceptionForHR (E_INVALIDARG);
			Assert.AreEqual (typeof (ArgumentException), ex.GetType (), "E_INVALIDARG");

			ex = Marshal.GetExceptionForHR (ERROR_SHARING_VIOLATION);
			Assert.AreEqual (typeof (FileLoadException), ex.GetType (), "ERROR_SHARING_VIOLATION");
		}
		bool RunningOnMono {
			get {
				return (Type.GetType ("System.MonoType", false) != null);
			}
		}
		bool RunningOnUnix {
			get {
				int platform = (int) Environment.OSVersion.Platform;
				return ((platform == 4) || (platform == 128) || (platform == 6));
			}
		}

		internal struct BRECORD
		{
			public IntPtr pvRecord;
			public IntPtr pRecInfo;
		}

		[StructLayout(LayoutKind.Explicit)]
		internal struct VariantStruct
		{
			[FieldOffset(0)]
			public short vt;

			[FieldOffset(8)]
			public IntPtr ptr;

			[FieldOffset(8)]
			public long l;

			[FieldOffset(8)]
			public BRECORD brecord;
		}

		static void CheckVariant (object obj, VarEnum vt, long value, object expected)
		{
			IntPtr native = Marshal.AllocCoTaskMem (Marshal.SizeOf (typeof (VariantStruct)));
			try {
				Marshal.StructureToPtr (default (VariantStruct), native, false);
				Marshal.GetNativeVariantForObject (obj, native);
				VariantStruct variant = (VariantStruct) Marshal.PtrToStructure (native, typeof (VariantStruct));
				Assert.AreEqual (vt, (VarEnum) variant.vt, "vt");
				if (vt != VarEnum.VT_NULL)
					Assert.AreEqual (value, vt == VarEnum.VT_UI2 ? (ushort) variant.l : (uint) variant.l, "value");
				Assert.AreEqual (expected, Marshal.GetObjectForNativeVariant (native), "object");
			} catch (PlatformNotSupportedException) { // FULLAOT
				Assert.Ignore ("Platform doesn't support Marshal.GetNativeVariantForObject");
			} finally {
				Marshal.FreeCoTaskMem (native);
			}
		}

		[Test]
		public void TestDBNullVariant ()
		{
			CheckVariant (DBNull.Value, VarEnum.VT_NULL, 0, DBNull.Value);
		}

		[Test]
		public void TestMissingVariant ()
		{
			CheckVariant (Type.Missing, VarEnum.VT_ERROR, 0x80020004, Type.Missing);
			CheckVariant (new ErrorWrapper (5), VarEnum.VT_ERROR, 5, 5);
		}

		[Test]
		public void TestCharVariant ()
		{
			CheckVariant ('A', VarEnum.VT_UI2, 65, (ushort) 65);
		}

		[Test]
		public void TestNullWrapperVariant ()
		{
			CheckVariant (new DispatchWrapper (null), VarEnum.VT_DISPATCH, 0, null);
			CheckVariant (new UnknownWrapper (null), VarEnum.VT_UNKNOWN, 0, null);
		}

		static object VariantRoundTrip (object obj)
		{
			IntPtr native = Marshal.AllocCoTaskMem (Marshal.SizeOf (typeof (VariantStruct)));
			try {
				Marshal.StructureToPtr (default (VariantStruct), native, false);
				Marshal.GetNativeVariantForObject (obj, native);
				return Marshal.GetObjectForNativeVariant (native);
			} finally {
				Marshal.FreeCoTaskMem (native);
			}
		}

		[Test]
		public void TestArrayVariant ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("SAFEARRAY needs oleaut32");

			CollectionAssert.AreEqual (new object [] { DBNull.Value, Type.Missing, null, true, 1 },
				(object []) VariantRoundTrip (new object [] { DBNull.Value, Type.Missing, null, true, 1 }), "object");
			CollectionAssert.AreEqual (new string [] { null, "a" }, (string []) VariantRoundTrip (new string [] { null, "a" }), "string");
			CollectionAssert.AreEqual (new ushort [] { 97 }, (ushort []) VariantRoundTrip (new char [] { 'a' }), "char");
			CollectionAssert.AreEqual (new int [] { 5 }, (int []) VariantRoundTrip (new DayOfWeek [] { DayOfWeek.Friday }), "enum");
			CollectionAssert.AreEqual (new uint [] { 0x80020004 },
				(uint []) VariantRoundTrip (new ErrorWrapper [] { new ErrorWrapper (unchecked ((int) 0x80020004)) }), "error");
			CollectionAssert.AreEqual (new object [] { null }, (object []) VariantRoundTrip (new DispatchWrapper [] { new DispatchWrapper (null) }), "dispatch");
			CollectionAssert.AreEqual (new object [] { null }, (object []) VariantRoundTrip (new UnknownWrapper [] { new UnknownWrapper (null) }), "unknown");
		}

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		[return: MarshalAs (UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_I4)]
		delegate int [] ReturnSafeArrayDelegate (IntPtr count, IntPtr b, IntPtr c, IntPtr d);

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		[return: MarshalAs (UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_UNKNOWN)]
		delegate object [] ReturnObjectSafeArrayDelegate (IntPtr count, IntPtr b, IntPtr c, IntPtr d);

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate IntPtr OutSafeArraysDelegate (
			IntPtr a,
			IntPtr b,
			[MarshalAs (UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] out object [,] objects,
			[MarshalAs (UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_I4)] out int [] numbers);

		[DllImport ("user32", EntryPoint = "CallWindowProcW")]
		static extern IntPtr CallCallback (Delegate callback, IntPtr a, IntPtr b, IntPtr c, IntPtr d);

		[DllImport ("user32", EntryPoint = "CallWindowProcW")]
		static extern IntPtr CallCallback (
			Delegate callback,
			IntPtr a,
			IntPtr b,
			[MarshalAs (UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] out object [,] objects,
			[MarshalAs (UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_I4)] out int [] numbers);

		[DllImport ("oleaut32")]
		[return: MarshalAs (UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_I4)]
		static extern int [] SafeArrayCreateVector (ushort vt, int lowerBound, uint count);

		[DllImport ("oleaut32")]
		static extern int SafeArrayGetElement (IntPtr array, ref int index, out int value);

		[DllImport ("oleaut32")]
		static extern int SafeArrayGetElement (IntPtr array, ref int index, out IntPtr value);

		[DllImport ("oleaut32")]
		static extern int SafeArrayGetUBound (IntPtr array, uint dimension, out int bound);

		[DllImport ("oleaut32")]
		static extern int SafeArrayDestroy (IntPtr array);

		static IntPtr CallReturningPointer (Delegate callback, int count)
		{
			return CallCallback (callback, (IntPtr) count, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
		}

		[Test]
		public void TestSafeArrayResult ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("SAFEARRAY needs oleaut32");

			CollectionAssert.AreEqual (new int [3], SafeArrayCreateVector ((ushort) VarEnum.VT_I4, 0, 3), "three");
			CollectionAssert.AreEqual (new int [0], SafeArrayCreateVector ((ushort) VarEnum.VT_I4, 0, 0), "empty");
			Assert.IsNull (SafeArrayCreateVector (0xffff, 0, 3), "null");
		}

		[Test]
		public void TestSafeArrayCallbackResult ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("SAFEARRAY needs oleaut32");

			ReturnSafeArrayDelegate numbers = (count, b, c, d) => null;
			Assert.AreEqual (IntPtr.Zero, CallReturningPointer (numbers, 0), "null");

			numbers = (count, b, c, d) => new int [] { 7, (int) count };
			IntPtr array = CallReturningPointer (numbers, 5);
			int bound, value, index = 1;
			Assert.AreEqual (0, SafeArrayGetUBound (array, 1, out bound), "bound result");
			Assert.AreEqual (1, bound, "bound");
			Assert.AreEqual (0, SafeArrayGetElement (array, ref index, out value), "element result");
			Assert.AreEqual (5, value, "element");
			Assert.AreEqual (0, SafeArrayDestroy (array), "destroy");

			object item = new object ();
			ReturnObjectSafeArrayDelegate objects = (count, b, c, d) => new object [] { item };
			array = CallReturningPointer (objects, 1);
			IntPtr unknown, expected = Marshal.GetIUnknownForObject (item);
			index = 0;
			Assert.AreEqual (0, SafeArrayGetElement (array, ref index, out unknown), "object result");
			Assert.AreEqual (expected, unknown, "object");
			Marshal.Release (unknown);
			Marshal.Release (expected);
			Assert.AreEqual (0, SafeArrayDestroy (array), "destroy objects");
		}

		[ComVisible (true), InterfaceType (ComInterfaceType.InterfaceIsIUnknown)]
		public interface IUnknownItem
		{
		}

		[ComVisible (true), InterfaceType (ComInterfaceType.InterfaceIsDual)]
		public interface IDualItem
		{
		}

		[ComVisible (true)]
		public class ArrayItem : IUnknownItem, IDualItem
		{
		}

		class PrivateArrayItem : IUnknownItem, IDualItem
		{
		}

		[ComVisible (true), InterfaceType (ComInterfaceType.InterfaceIsIUnknown)]
		public interface IArrayProvider
		{
			IUnknownItem [] GetUnknownItems ();
			IDualItem [] GetDualItems ();
			ArrayItem [] GetItems ();
		}

		[ComVisible (true)]
		public class ArrayProvider : IArrayProvider
		{
			public IUnknownItem [] GetUnknownItems ()
			{
				return new IUnknownItem [] { new PrivateArrayItem (), null };
			}

			public IDualItem [] GetDualItems ()
			{
				return new IDualItem [] { new PrivateArrayItem (), null };
			}

			public ArrayItem [] GetItems ()
			{
				return new ArrayItem [] { new ArrayItem (), null };
			}
		}

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int GetArrayDelegate (IntPtr provider, out IntPtr array);

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		[return: MarshalAs (UnmanagedType.SafeArray)]
		delegate IDualItem [] ReturnDualSafeArrayDelegate (IntPtr a, IntPtr b, IntPtr c, IntPtr d);

		[DllImport ("oleaut32")]
		static extern int VariantClear (IntPtr variant);

		[DllImport ("oleaut32")]
		static extern int SafeArrayGetVartype (IntPtr array, out ushort vt);

		static void CheckInterfaceArray (IntPtr array, string message)
		{
			ushort vt;
			Assert.AreEqual (0, SafeArrayGetVartype (array, out vt), message + " type result");
			Assert.AreEqual (VarEnum.VT_UNKNOWN, (VarEnum) vt, message + " type");
			for (int i = 0; i < 2; i++) {
				IntPtr element;
				int index = i;
				Assert.AreEqual (0, SafeArrayGetElement (array, ref index, out element), message + " element result");
				Assert.AreEqual (i == 1, element == IntPtr.Zero, message + " element " + i);
				if (element != IntPtr.Zero)
					Marshal.Release (element);
			}
			Assert.AreEqual (0, SafeArrayDestroy (array), message + " destroy");
		}

		[Test]
		public void TestSafeArrayOfInterfaces ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("SAFEARRAY needs oleaut32");

			IntPtr provider = Marshal.GetComInterfaceForObject (new ArrayProvider (), typeof (IArrayProvider));
			string [] names = { "IUnknown", "dual", "class" };
			for (int i = 0; i < names.Length; i++) {
				IntPtr method = Marshal.ReadIntPtr (Marshal.ReadIntPtr (provider), (3 + i) * IntPtr.Size);
				var get_array = (GetArrayDelegate) Marshal.GetDelegateForFunctionPointer (method, typeof (GetArrayDelegate));
				IntPtr array;
				Assert.AreEqual (0, get_array (provider, out array), names [i] + " result");
				CheckInterfaceArray (array, names [i]);
			}
			Marshal.Release (provider);

			ReturnDualSafeArrayDelegate callback = (a, b, c, d) => new IDualItem [] { new PrivateArrayItem (), null };
			CheckInterfaceArray (CallReturningPointer (callback, 0), "callback");
		}

		[DllImport ("oleaut32", EntryPoint = "SafeArrayCreateVector")]
		[return: MarshalAs (UnmanagedType.SafeArray)]
		static extern IDualItem [] CreateDualVector (ushort vt, int lowerBound, uint count);

		[DllImport ("oleaut32", EntryPoint = "SafeArrayCreateVector")]
		[return: MarshalAs (UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_UNKNOWN)]
		static extern object [] CreateUnknownVector (ushort vt, int lowerBound, uint count);

		[Test]
		public void TestInterfaceSafeArrayResult ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("SAFEARRAY needs oleaut32");

			Assert.AreEqual (2, CreateDualVector ((ushort) VarEnum.VT_UNKNOWN, 0, 2).Length, "default, VT_UNKNOWN");
			Assert.AreEqual (2, CreateDualVector ((ushort) VarEnum.VT_DISPATCH, 0, 2).Length, "default, VT_DISPATCH");
			Assert.AreEqual (2, CreateUnknownVector ((ushort) VarEnum.VT_DISPATCH, 0, 2).Length, "VT_UNKNOWN, VT_DISPATCH");
			Assert.Throws<SafeArrayTypeMismatchException> (() => CreateDualVector ((ushort) VarEnum.VT_I4, 0, 2), "VT_I4");
		}

		[Test]
		public void TestEmptySafeArrayOutArguments ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("SAFEARRAY needs oleaut32");

			foreach (var size in new int [][] { new int [] { 2, 0 }, new int [] { 0, 2 }, new int [] { 0, 0 } }) {
				OutSafeArraysDelegate callback = delegate (IntPtr a, IntPtr b, out object [,] o, out int [] n) {
					o = new object [size [0], size [1]];
					n = new int [0];
					return IntPtr.Zero;
				};
				object [,] objects;
				int [] numbers;
				CallCallback (callback, IntPtr.Zero, IntPtr.Zero, out objects, out numbers);
				string message = size [0] + "x" + size [1];
				Assert.AreEqual (size [0], objects.GetLength (0), message + " rows");
				Assert.AreEqual (size [1], objects.GetLength (1), message + " columns");
				Assert.AreEqual (0, numbers.Length, message + " numbers");
			}
		}

		[Test]
		public void TestInterfaceArrayVariant ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("SAFEARRAY needs oleaut32");

			CheckArrayVariantType (new IUnknownItem [] { new PrivateArrayItem () }, VarEnum.VT_UNKNOWN);
			CheckArrayVariantType (new IDualItem [] { new ArrayItem () }, VarEnum.VT_DISPATCH);
			CheckArrayVariantType (new ArrayItem [] { new ArrayItem () }, VarEnum.VT_DISPATCH);
			CheckArrayVariantType (new PrivateArrayItem [] { new PrivateArrayItem () }, VarEnum.VT_UNKNOWN);
		}

		static void CheckArrayVariantType (Array array, VarEnum expected)
		{
			IntPtr variant = Marshal.AllocCoTaskMem (32);
			Marshal.GetNativeVariantForObject (array, variant);
			Assert.AreEqual (VarEnum.VT_ARRAY | expected, (VarEnum) Marshal.ReadInt16 (variant), array.GetType ().Name);
			Assert.AreEqual (0, VariantClear (variant), "clear");
			Marshal.FreeCoTaskMem (variant);
		}

		[Test]
		public void TestSafeArrayOutArguments ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("SAFEARRAY needs oleaut32");

			OutSafeArraysDelegate callback = delegate (IntPtr a, IntPtr b, out object [,] o, out int [] n) {
				o = new object [,] { { 1, "two" }, { null, 4 } };
				n = new int [] { 5, 6, 7 };
				return (IntPtr) 8;
			};
			object [,] objects;
			int [] numbers;
			Assert.AreEqual ((IntPtr) 8, CallCallback (callback, IntPtr.Zero, IntPtr.Zero, out objects, out numbers), "result");

			Assert.AreEqual (new object [,] { { 1, "two" }, { null, 4 } }, objects, "objects");
			Assert.AreEqual (new int [] { 5, 6, 7 }, numbers, "numbers");
		}

		[ComVisible (true)]
		[ClassInterface (ClassInterfaceType.AutoDispatch)]
		public class OptionalArguments
		{
			public string Required (object value) { return "called"; }
			public string RequiredInt (int value) { return "called"; }
			public string Optional ([Optional] object value) { return value == Type.Missing ? "missing" : "other"; }
			public string OptionalInt ([Optional] int value) { return "called"; }
			public string Default (int value = 5) { return value.ToString (); }
			public string String (string value) { return value == null ? "null" : "other"; }
			public string Object (object value) { return value == DBNull.Value ? "DBNull" : "other"; }
		}

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int GetIDsOfNamesDelegate (IntPtr self, ref Guid riid, ref IntPtr names, int count, int lcid, out int id);

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int InvokeDelegate (IntPtr self, int id, ref Guid riid, int lcid, short flags, IntPtr [] dispParams, IntPtr result, IntPtr excepInfo, IntPtr argErr);

		static T GetComMethod<T> (IntPtr obj, int slot)
		{
			IntPtr method = Marshal.ReadIntPtr (Marshal.ReadIntPtr (obj), slot * IntPtr.Size);
			return (T) (object) Marshal.GetDelegateForFunctionPointer (method, typeof (T));
		}

		static void CheckDispatchCall (string name, VarEnum vt, long value, int expectedResult, string expected)
		{
			int size = Marshal.SizeOf (typeof (VariantStruct));
			IntPtr dispatch = Marshal.GetIDispatchForObject (new OptionalArguments ());
			IntPtr variants = Marshal.AllocCoTaskMem (2 * size);
			IntPtr nativeName = Marshal.StringToCoTaskMemUni (name);
			try {
				Guid guid = Guid.Empty;
				int id;
				Assert.AreEqual (0, GetComMethod<GetIDsOfNamesDelegate> (dispatch, 5) (dispatch, ref guid, ref nativeName, 1, 0, out id), name);

				IntPtr result = new IntPtr (variants.ToInt64 () + size);
				Marshal.StructureToPtr (new VariantStruct { vt = (short) vt, l = value }, variants, false);
				Marshal.StructureToPtr (default (VariantStruct), result, false);
				// DISPPARAMS: arguments, names, and the two counts
				IntPtr [] dispParams = { variants, IntPtr.Zero, new IntPtr (1), IntPtr.Zero };
				int hr = GetComMethod<InvokeDelegate> (dispatch, 6) (dispatch, id, ref guid, 0, 1, dispParams, result, IntPtr.Zero, IntPtr.Zero);
				Assert.AreEqual (expectedResult, hr, name);
				Assert.AreEqual (expected, Marshal.GetObjectForNativeVariant (result), name);
			} finally {
				Marshal.FreeCoTaskMem (nativeName);
				Marshal.FreeCoTaskMem (variants);
				Marshal.Release (dispatch);
			}
		}

		[Test]
		public void TestDispatchOmittedArgument ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("IDispatch needs Windows");

			const int omitted = unchecked ((int) 0x80020004);
			CheckDispatchCall ("Required", VarEnum.VT_ERROR, omitted, unchecked ((int) 0x80070057), null);
			CheckDispatchCall ("RequiredInt", VarEnum.VT_ERROR, omitted, unchecked ((int) 0x80070057), null);
			CheckDispatchCall ("Optional", VarEnum.VT_ERROR, omitted, 0, "missing");
			CheckDispatchCall ("OptionalInt", VarEnum.VT_ERROR, omitted, unchecked ((int) 0x80020005), null);
			CheckDispatchCall ("Default", VarEnum.VT_ERROR, omitted, 0, "5");
			CheckDispatchCall ("Default", VarEnum.VT_ERROR, 7, 0, "7");
			IntPtr code = Marshal.AllocCoTaskMem (4);
			Marshal.WriteInt32 (code, omitted);
			CheckDispatchCall ("Default", VarEnum.VT_BYREF | VarEnum.VT_ERROR, code.ToInt64 (), 0, "5");
			Marshal.FreeCoTaskMem (code);
			CheckDispatchCall ("String", VarEnum.VT_NULL, 0, 0, "null");
			CheckDispatchCall ("Object", VarEnum.VT_NULL, 0, 0, "DBNull");
		}

		[Test]
		public void TestStringToVariant () {
			IntPtr nativeVariant = Marshal.AllocCoTaskMem (Marshal.SizeOf(typeof(VariantStruct)));

			try {
				Marshal.GetNativeVariantForObject ("test string", nativeVariant);
			} catch (PlatformNotSupportedException e) { // FULLAOT
				Marshal.FreeCoTaskMem (nativeVariant);
				return;
			}

			VariantStruct variantStruct = (VariantStruct)Marshal.PtrToStructure (nativeVariant, typeof(VariantStruct));
			Marshal.FreeCoTaskMem (nativeVariant);

			Assert.AreEqual ((short)VarEnum.VT_BSTR, variantStruct.vt);
			Assert.AreEqual ("test string", Marshal.PtrToStringBSTR (variantStruct.ptr));

			Marshal.FreeBSTR (variantStruct.ptr);
		}

		[Test]
		public void TestVariantToString () {
			VariantStruct variantStruct = default(VariantStruct);

			variantStruct.vt = (short)VarEnum.VT_BSTR;
			variantStruct.ptr = Marshal.StringToBSTR ("test string");

			IntPtr nativeVariant = Marshal.AllocCoTaskMem (Marshal.SizeOf (typeof(VariantStruct)));
			Marshal.StructureToPtr (variantStruct, nativeVariant, false);
			try {
				Assert.AreEqual ("test string", Marshal.GetObjectForNativeVariant (nativeVariant));
			} catch (PlatformNotSupportedException e) { // FULLAOT
				Marshal.FreeBSTR (variantStruct.ptr);
				Marshal.FreeCoTaskMem (nativeVariant);
				return;
			}

			Marshal.FreeBSTR (variantStruct.ptr);
			variantStruct.ptr = IntPtr.Zero;
			Marshal.StructureToPtr (variantStruct, nativeVariant, false);
			Assert.IsNull (Marshal.GetObjectForNativeVariant (nativeVariant));

			Marshal.FreeCoTaskMem (nativeVariant);
		}

#if !MOBILE
		[DllImport ("kernel32.dll", SetLastError = true)]
		[PreserveSig]
		static extern uint GetModuleFileName (
			[In]
			IntPtr hModule,
			[Out]
			StringBuilder lpFilename,
			[In]
			[MarshalAs (UnmanagedType.U4)]
			int nSize
		);
#endif

#if !FULL_AOT_RUNTIME
		[StructLayout( LayoutKind.Sequential, Pack = 1 )]
		public class FourByteStruct
		{
			public UInt16 value1;
			public UInt16 value2;
		}

		[StructLayout( LayoutKind.Sequential, Pack = 1 )]
		public class ByteArrayFourByteStruct : FourByteStruct
		{
			[MarshalAs( UnmanagedType.ByValArray, SizeConst = 5 )]
			public byte[] array;
		}

		[StructLayout( LayoutKind.Sequential, Pack = 1 )]
		public class SingleByteStruct
		{
			public byte value1;
		}

		[StructLayout( LayoutKind.Sequential, Pack = 1 )]
		public class ByteArraySingleByteStruct : SingleByteStruct
		{
			[MarshalAs( UnmanagedType.ByValArray, SizeConst = 5 )]
			public byte[] array1;
			public byte value2;
		}

		[StructLayout( LayoutKind.Sequential, Pack = 1 )]
		public class ByteArraySingleByteChildStruct : ByteArraySingleByteStruct
		{
			[MarshalAs( UnmanagedType.ByValArray, SizeConst = 5 )]
			public byte[] array2;
		}

		[Test]
		public void CheckByteArrayFourByteStruct()
		{
			ByteArrayFourByteStruct myStruct = new ByteArrayFourByteStruct
			{ value1 = 42, value2 = 53, array = Encoding.UTF8.GetBytes( "Hello" ) };

			byte[] buffer = Serialize (myStruct);

			UInt16 value1 = BitConverter.ToUInt16 (buffer, 0);
			UInt16 value2 = BitConverter.ToUInt16 (buffer, 2);
			string array = Encoding.UTF8.GetString (buffer, 4, 5);

			Assert.AreEqual((UInt16)42, value1);
			Assert.AreEqual((UInt16)53, value2);
			Assert.AreEqual ("Hello", array);
		}

		[Test]
		public void CheckByteArraySingleByteChildStruct()
		{
			ByteArraySingleByteChildStruct myStruct = new ByteArraySingleByteChildStruct
			{ value1 = 42, array1 = Encoding.UTF8.GetBytes( "Hello" ), value2 = 53,  array2 = Encoding.UTF8.GetBytes( "World" ) };

			byte[] array = Serialize (myStruct);

			byte value1 = array [0];
			string array1 = Encoding.UTF8.GetString (array, 1, 5);
			byte value2 = array [6];
			string array2 = Encoding.UTF8.GetString (array, 7, 5);

			Assert.AreEqual((byte)42, value1);
			Assert.AreEqual ("Hello", array1);
			Assert.AreEqual((byte)53, value2);
			Assert.AreEqual ("World", array2);
		}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public struct FiveByteStruct
		{
			public uint uIntField;
			public byte byteField;
		};

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class Base
		{
			public ushort firstUShortField;
			public ushort secondUShortField;
		}

		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public class Derived : Base
		{
			[MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
			public FiveByteStruct[] arrayField;
		}

		[Test]
		public void CheckPtrToStructureWithFixedArrayAndBaseClassFields()
		{
			const int arraySize = 6;
			var derived = new Derived
			{
				arrayField = new FiveByteStruct[arraySize],
				firstUShortField = 42,
				secondUShortField = 43
			};

			for (var i = 0; i < arraySize; ++i)
			{
				derived.arrayField[i].byteField = (byte)i;
				derived.arrayField[i].uIntField = (uint)i * 10;
			}

			var array = Serialize(derived);
			var deserializedDerived = Deserialize<Derived>(array);

			Assert.AreEqual(derived.firstUShortField, deserializedDerived.firstUShortField, "The firstUShortField differs, which is not expected.");
			Assert.AreEqual(derived.secondUShortField, deserializedDerived.secondUShortField, "The secondUShortField differs, which is not expected.");

			for (var i = 0; i < arraySize; ++i)
			{
				Assert.AreEqual(derived.arrayField[i].byteField, deserializedDerived.arrayField[i].byteField, string.Format("The byteField at index {0} differs, which is not expected.", i));
				Assert.AreEqual(derived.arrayField[i].uIntField, deserializedDerived.arrayField[i].uIntField, string.Format("The uIntField at index {0} differs, which is not expected.", i));
			}
		}

		public static byte[] Serialize( object obj )
		{
			int nTypeSize = Marshal.SizeOf( obj );
			byte[] arrBuffer = new byte[nTypeSize];

			GCHandle hGCHandle = GCHandle.Alloc( arrBuffer, GCHandleType.Pinned );
			IntPtr pBuffer = hGCHandle.AddrOfPinnedObject();
			Marshal.StructureToPtr( obj, pBuffer, false );
			hGCHandle.Free();

			return arrBuffer;
		}

		public static T Deserialize<T>(byte[] buffer)
		{
			var handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
			var pBuffer = handle.AddrOfPinnedObject();
			var objResult = (T)Marshal.PtrToStructure(pBuffer, typeof(T));
			handle.Free();

			return objResult;
		}
#endif

#if !MOBILE
		[DllImport ("ole32", EntryPoint = "CreateBindCtx")]
		static extern int CreateBindCtxRef (int reserved, [MarshalAs (UnmanagedType.Interface)] ref object bindCtx);

		[DllImport ("ole32", EntryPoint = "CreateBindCtx")]
		static extern int CreateBindCtxInOut (int reserved, [In, Out, MarshalAs (UnmanagedType.Interface)] ref object bindCtx);

		// takes no parameter, so it leaves the pointer alone
		[DllImport ("kernel32", EntryPoint = "GetTickCount", CallingConvention = CallingConvention.Cdecl)]
		static extern int LeaveRef ([MarshalAs (UnmanagedType.Interface)] ref object obj);

		[DllImport ("kernel32", EntryPoint = "GetTickCount", CallingConvention = CallingConvention.Cdecl)]
		static extern int LeaveInOut ([In, Out, MarshalAs (UnmanagedType.Interface)] ref object obj);

		static int GetRefCount (object obj)
		{
			IntPtr unknown = Marshal.GetIUnknownForObject (obj);
			return Marshal.Release (unknown);
		}

		[Test]
		public void RefInterfaceParameter ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("COM needs Windows.");

			object obj = null;
			Assert.AreEqual (0, CreateBindCtxRef (0, ref obj), "#1");
			Assert.IsTrue (obj is global::System.Runtime.InteropServices.ComTypes.IBindCtx, "#2");

			object same = obj;
			int count = GetRefCount (obj);
			LeaveRef (ref same);
			Assert.AreSame (obj, same, "#3");
			Assert.AreEqual (count, GetRefCount (obj), "#4");
			LeaveInOut (ref same);
			Assert.AreSame (obj, same, "#5");
			Assert.AreEqual (count, GetRefCount (obj), "#6");

			object other = null;
			Assert.AreEqual (0, CreateBindCtxInOut (0, ref other), "#7");
			Assert.IsTrue (other is global::System.Runtime.InteropServices.ComTypes.IBindCtx, "#8");
			Assert.AreNotSame (obj, other, "#9");

			object nothing = null;
			LeaveRef (ref nothing);
			Assert.IsNull (nothing, "#10");

			object managed = new object ();
			object sameManaged = managed;
			LeaveRef (ref sameManaged);
			Assert.AreSame (managed, sameManaged, "#11");
			Assert.AreEqual (0, CreateBindCtxRef (0, ref sameManaged), "#12");
			Assert.IsTrue (sameManaged is global::System.Runtime.InteropServices.ComTypes.IBindCtx, "#13");
		}

		[DllImport ("oleaut32", EntryPoint = "VariantCopy")]
		static extern int VariantCopyArray ([In, Out, MarshalAs (UnmanagedType.LPArray)] object[] dest, [In, MarshalAs (UnmanagedType.LPArray)] object[] src);

		[DllImport ("oleaut32", EntryPoint = "VariantCopy")]
		static extern int VariantCopyOut ([Out, MarshalAs (UnmanagedType.LPArray)] object[] dest, [In, MarshalAs (UnmanagedType.LPArray)] object[] src);

		// succeeds without a look at the variants
		[DllImport ("kernel32", EntryPoint = "SetLastError")]
		static extern void SetLastErrorVariants ([In, Out, MarshalAs (UnmanagedType.LPArray)] object[] variants);

		static int LeaveVariants (object[] variants)
		{
			SetLastErrorVariants (variants);
			return 0;
		}

		[DllImport ("kernel32", EntryPoint = "GetTickCount", CallingConvention = CallingConvention.Cdecl)]
		static extern int LeaveVariantsRef ([In, Out, MarshalAs (UnmanagedType.LPArray, SizeParamIndex = 1)] ref object[] variants, int count);

		[DllImport ("kernel32", EntryPoint = "GetTickCount", CallingConvention = CallingConvention.Cdecl)]
		static extern int LeaveVariantsOut ([MarshalAs (UnmanagedType.LPArray, SizeParamIndex = 1)] out object[] variants, int count);

		[Test]
		public void ObjectArrayParameter ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("VARIANT needs Windows.");

			foreach (object value in new object[] { 5, "text", 2.5, true, null, DBNull.Value }) {
				object[] src = { value, "not copied" };
				object[] dest = { "replaced", 7 };
				Assert.AreEqual (0, VariantCopyArray (dest, src), "#1 " + value);
				Assert.AreEqual (value, dest [0], "#2 " + value);
				Assert.AreEqual (7, dest [1], "#3 " + value);
				Assert.AreEqual (value, src [0], "#4 " + value);
			}

			object[] copy = { 1 };
			string[] text = { "text" };
			Assert.AreEqual (0, VariantCopyArray (copy, text), "#5");
			Assert.AreEqual ("text", copy [0], "#6");
			Assert.AreEqual ("text", text [0], "#7");
			Assert.AreEqual (0, VariantCopyArray (copy, new string[] { null }), "#8");
			Assert.IsNull (copy [0], "#9");

			object[] result = { "replaced", 7 };
			Assert.AreEqual (0, VariantCopyOut (result, new object[] { 5 }), "#10");
			Assert.AreEqual (5, result [0], "#11");
			Assert.IsNull (result [1], "#12");

			Assert.AreEqual (0, LeaveVariants (new object [0]), "#13");
			Assert.AreEqual (0, LeaveVariants (null), "#14");
			object[] large = new object [200000];
			large [large.Length - 1] = "last";
			Assert.AreEqual (0, LeaveVariants (large), "#15");
			Assert.AreEqual ("last", large [large.Length - 1], "#16");

			object[] byRef = { "text", 3 };
			LeaveVariantsRef (ref byRef, 2);
			Assert.AreEqual (new object[] { "text", 3 }, byRef, "#17");
			object[] none = null;
			LeaveVariantsRef (ref none, 2);
			LeaveVariantsOut (out none, 2);
		}

		class StringEnumerator : global::System.Runtime.InteropServices.ComTypes.IEnumString
		{
			readonly string[] values;
			int current;

			public StringEnumerator (params string[] values)
			{
				this.values = values;
			}

			public int Next (int celt, string[] rgelt, IntPtr pceltFetched)
			{
				int fetched = 0;
				while (fetched < celt && current < values.Length)
					rgelt [fetched++] = values [current++];
				if (pceltFetched != IntPtr.Zero)
					Marshal.WriteInt32 (pceltFetched, fetched);
				return fetched == celt ? 0 : 1;
			}

			public int Skip (int celt)
			{
				current += celt;
				return 0;
			}

			public void Reset ()
			{
				current = 0;
			}

			public void Clone (out global::System.Runtime.InteropServices.ComTypes.IEnumString ppenum)
			{
				ppenum = new StringEnumerator (values);
			}
		}

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate int EnumStringNext (IntPtr self, int celt, IntPtr rgelt, IntPtr pceltFetched);

		static void CheckOwnedString (IntPtr native, string expected, string message)
		{
			Assert.AreEqual (expected, Marshal.PtrToStringUni (native), message + " value");
			Marshal.WriteInt16 (native, 'X');
			Assert.AreEqual ("tools", expected, message + " managed string");
			Marshal.FreeCoTaskMem (native);
		}

		[Test]
		public void OutStringArrayToNative ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("COM needs Windows.");

			string value = new string ("tools".ToCharArray ());
			IntPtr obj = Marshal.GetComInterfaceForObject (new StringEnumerator (value, value, value), typeof (global::System.Runtime.InteropServices.ComTypes.IEnumString));
			IntPtr strings = Marshal.AllocCoTaskMem (2 * IntPtr.Size);
			IntPtr fetched = Marshal.AllocCoTaskMem (4);
			try {
				var next = (EnumStringNext) Marshal.GetDelegateForFunctionPointer (Marshal.ReadIntPtr (Marshal.ReadIntPtr (obj), 3 * IntPtr.Size), typeof (EnumStringNext));

				Assert.AreEqual (0, next (obj, 2, strings, fetched), "#1");
				Assert.AreEqual (2, Marshal.ReadInt32 (fetched), "#2");
				IntPtr first = Marshal.ReadIntPtr (strings), second = Marshal.ReadIntPtr (strings, IntPtr.Size);
				Assert.AreNotEqual (first, second, "#3");
				CheckOwnedString (first, value, "#4");
				CheckOwnedString (second, value, "#5");

				Assert.AreEqual (1, next (obj, 2, strings, fetched), "#6");
				Assert.AreEqual (1, Marshal.ReadInt32 (fetched), "#7");
				CheckOwnedString (Marshal.ReadIntPtr (strings), value, "#8");
				Assert.AreEqual (IntPtr.Zero, Marshal.ReadIntPtr (strings, IntPtr.Size), "#9");
			} finally {
				Marshal.FreeCoTaskMem (fetched);
				Marshal.FreeCoTaskMem (strings);
				Marshal.Release (obj);
			}
		}

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate IntPtr RefStringCallback (IntPtr hwnd, int msg, IntPtr wParam, [MarshalAs (UnmanagedType.LPWStr)] ref string text);

		[DllImport ("user32")]
		static extern IntPtr CallWindowProcW (RefStringCallback callback, IntPtr hwnd, int msg, IntPtr wParam, ref IntPtr text);

		[Test]
		public void RefStringToNative ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			string value = new string ("tools".ToCharArray ());
			RefStringCallback callback = delegate (IntPtr hwnd, int msg, IntPtr wParam, ref string text) {
				text = value;
				return (IntPtr) 1;
			};
			IntPtr first = IntPtr.Zero, second = IntPtr.Zero;
			Assert.AreEqual ((IntPtr) 1, CallWindowProcW (callback, IntPtr.Zero, 0, IntPtr.Zero, ref first), "#1");
			Assert.AreEqual ((IntPtr) 1, CallWindowProcW (callback, IntPtr.Zero, 0, IntPtr.Zero, ref second), "#2");
			Assert.AreNotEqual (first, second, "#3");
			CheckOwnedString (first, value, "#4");
			CheckOwnedString (second, value, "#5");
			GC.KeepAlive (callback);
		}

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate IntPtr PointerCallback (IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

		[DllImport ("user32")]
		static extern IntPtr CallWindowProcW (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [In, Out, MarshalAs (UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPWStr)] string[] strings);

		[DllImport ("user32", EntryPoint = "CallWindowProcW")]
		static extern IntPtr CallWindowProcT (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [In, Out, MarshalAs (UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPTStr)] string[] strings);

		[DllImport ("user32", EntryPoint = "CallWindowProcW")]
		static extern IntPtr CallWindowProcIn (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [In, MarshalAs (UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPTStr)] string[] strings);

		static void CheckInOutStringArray (Action<PointerCallback, string[]> call, string message)
		{
			string value = new string ("tools".ToCharArray ());
			var strings = new string[] { value, value, null };
			string received = null;
			bool copied = false;

			PointerCallback replace = delegate (IntPtr hwnd, int msg, IntPtr wParam, IntPtr array) {
				IntPtr first = Marshal.ReadIntPtr (array), second = Marshal.ReadIntPtr (array, IntPtr.Size), third = Marshal.ReadIntPtr (array, 2 * IntPtr.Size);
				received = Marshal.PtrToStringUni (first) + "," + Marshal.PtrToStringUni (second) + "," + (third == IntPtr.Zero);
				copied = first != second;
				if (copied) {
					Marshal.FreeCoTaskMem (first);
					Marshal.FreeCoTaskMem (second);
				}
				Marshal.WriteIntPtr (array, IntPtr.Zero);
				Marshal.WriteIntPtr (array, IntPtr.Size, Marshal.StringToCoTaskMemUni ("second"));
				Marshal.WriteIntPtr (array, 2 * IntPtr.Size, Marshal.StringToCoTaskMemUni ("third"));
				return IntPtr.Zero;
			};
			call (replace, strings);
			Assert.AreEqual ("tools,tools,True", received, message + " received");
			Assert.IsTrue (copied, message + " copied");
			Assert.AreEqual (new string[] { null, "second", "third" }, strings, message + " replaced");

			strings = new string[] { value, null };
			PointerCallback write = delegate (IntPtr hwnd, int msg, IntPtr wParam, IntPtr array) {
				Marshal.WriteInt16 (Marshal.ReadIntPtr (array), 'X');
				return IntPtr.Zero;
			};
			call (write, strings);
			Assert.AreEqual (new string[] { "Xools", null }, strings, message + " written");
			Assert.AreEqual ("tools", value, message + " managed string");

			PointerCallback nothing = delegate { return IntPtr.Zero; };
			strings = new string[] { value, null, "" };
			call (nothing, strings);
			Assert.AreEqual (new string[] { "tools", null, "" }, strings, message + " unchanged");
			call (nothing, new string[0]);
			call (nothing, null);
		}

		[Test]
		public void InOutStringArray ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			CheckInOutStringArray ((callback, strings) => CallWindowProcW (callback, IntPtr.Zero, 0, IntPtr.Zero, strings), "LPWStr");
			CheckInOutStringArray ((callback, strings) => CallWindowProcT (callback, IntPtr.Zero, 0, IntPtr.Zero, strings), "LPTStr");
		}

		static void CheckInStringArray (Action<PointerCallback, string[]> call, string message)
		{
			string value = new string ("tools".ToCharArray ());
			var strings = new string[] { value, value, null };
			string received = null;
			bool copied = false;

			PointerCallback callback = delegate (IntPtr hwnd, int msg, IntPtr wParam, IntPtr array) {
				IntPtr first = Marshal.ReadIntPtr (array), second = Marshal.ReadIntPtr (array, IntPtr.Size);
				received = Marshal.PtrToStringUni (first) + "," + Marshal.PtrToStringUni (second);
				copied = first != second;
				if (!copied) {
					Marshal.WriteIntPtr (array, IntPtr.Zero);
					Marshal.WriteIntPtr (array, IntPtr.Size, IntPtr.Zero);
				}
				return IntPtr.Zero;
			};
			call (callback, strings);
			Assert.AreEqual ("tools,tools", received, message + " received");
			Assert.IsTrue (copied, message + " copied");
			Assert.AreEqual (new string[] { "tools", "tools", null }, strings, message + " unchanged");
		}

		[Test]
		public void InStringArray ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			CheckInStringArray ((callback, strings) => CallWindowProcIn (callback, IntPtr.Zero, 0, IntPtr.Zero, strings), "[In] LPTStr");
			CheckInStringArray ((callback, strings) => CallWithStringsW (callback, IntPtr.Zero, 0, IntPtr.Zero, strings), "[In] LPWStr");
			CheckInStringArray ((callback, strings) => CallWithPlainStringsW (callback, IntPtr.Zero, 0, IntPtr.Zero, strings), "LPWStr");
		}

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate IntPtr InRefStringCallback (IntPtr hwnd, int msg, IntPtr wParam, [In, MarshalAs (UnmanagedType.LPWStr)] ref string text);

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate IntPtr InOutRefStringCallback (IntPtr hwnd, int msg, IntPtr wParam, [In, Out, MarshalAs (UnmanagedType.LPWStr)] ref string text);

		[DllImport ("user32")]
		static extern IntPtr CallWindowProcW (InRefStringCallback callback, IntPtr hwnd, int msg, IntPtr wParam, ref IntPtr text);

		[DllImport ("user32")]
		static extern IntPtr CallWindowProcW (InOutRefStringCallback callback, IntPtr hwnd, int msg, IntPtr wParam, ref IntPtr text);

		[DllImport ("user32", EntryPoint = "CallWindowProcW")]
		static extern IntPtr CallWithRefW (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [MarshalAs (UnmanagedType.LPWStr)] ref string text);

		[DllImport ("user32", EntryPoint = "CallWindowProcW")]
		static extern IntPtr CallWithRefT (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [MarshalAs (UnmanagedType.LPTStr)] ref string text);

		[DllImport ("user32", EntryPoint = "CallWindowProcW")]
		static extern IntPtr CallWithInOutRefW (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [In, Out, MarshalAs (UnmanagedType.LPWStr)] ref string text);

		[DllImport ("user32", EntryPoint = "CallWindowProcW")]
		static extern IntPtr CallWithInRefW (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [In, MarshalAs (UnmanagedType.LPWStr)] ref string text);

		[DllImport ("user32", EntryPoint = "CallWindowProcW")]
		static extern IntPtr CallWithInRefT (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [In, MarshalAs (UnmanagedType.LPTStr)] ref string text);

		[DllImport ("user32", EntryPoint = "CallWindowProcA")]
		static extern IntPtr CallWithInOutRefA (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [In, Out, MarshalAs (UnmanagedType.LPStr)] ref string text);

		[DllImport ("user32", EntryPoint = "CallWindowProcW")]
		static extern IntPtr CallWithStringsW (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [In, MarshalAs (UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPWStr)] string[] strings);

		[DllImport ("user32", EntryPoint = "CallWindowProcW")]
		static extern IntPtr CallWithPlainStringsW (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [MarshalAs (UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPWStr)] string[] strings);

		[DllImport ("kernel32")]
		static extern bool IsBadReadPtr (IntPtr address, UIntPtr size);

		delegate IntPtr RefStringCall (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, ref string text);

		static readonly PointerCallback leaveText = delegate { return IntPtr.Zero; };

		static readonly PointerCallback writeText = delegate (IntPtr hwnd, int msg, IntPtr wParam, IntPtr cell) {
			Marshal.WriteInt16 (Marshal.ReadIntPtr (cell), 'X');
			return IntPtr.Zero;
		};

		static readonly PointerCallback clearText = delegate (IntPtr hwnd, int msg, IntPtr wParam, IntPtr cell) {
			Marshal.WriteIntPtr (cell, IntPtr.Zero);
			return IntPtr.Zero;
		};

		static void CheckCopiedString (RefStringCall call, string value, string message)
		{
			string text = value;
			bool copied = false;
			GCHandle handle = GCHandle.Alloc (value, GCHandleType.Pinned);
			PointerCallback look = delegate (IntPtr hwnd, int msg, IntPtr wParam, IntPtr cell) {
				IntPtr received = Marshal.ReadIntPtr (cell);
				copied = received != IntPtr.Zero && received != handle.AddrOfPinnedObject ();
				if (!copied)
					Marshal.WriteIntPtr (cell, IntPtr.Zero);
				return IntPtr.Zero;
			};
			call (look, IntPtr.Zero, 0, IntPtr.Zero, ref text);
			handle.Free ();
			Assert.IsTrue (copied, message + " copied");
		}

		static void CheckRefString (RefStringCall call, string message)
		{
			string value = new string ("tools".ToCharArray ()), text = value, received = null;

			CheckCopiedString (call, value, message);

			call (writeText, IntPtr.Zero, 0, IntPtr.Zero, ref text);
			Assert.AreEqual ("tools", value, message + " managed string");
			Assert.AreEqual ("Xools", text, message + " written");

			PointerCallback replace = delegate (IntPtr hwnd, int msg, IntPtr wParam, IntPtr cell) {
				IntPtr old = Marshal.ReadIntPtr (cell);
				received = Marshal.PtrToStringUni (old);
				Marshal.FreeCoTaskMem (old);
				Marshal.WriteIntPtr (cell, Marshal.StringToCoTaskMemUni ("second"));
				return IntPtr.Zero;
			};
			text = value;
			call (replace, IntPtr.Zero, 0, IntPtr.Zero, ref text);
			Assert.AreEqual ("tools", received, message + " received");
			Assert.AreEqual ("second", text, message + " replaced");

			text = value;
			call (clearText, IntPtr.Zero, 0, IntPtr.Zero, ref text);
			Assert.AreEqual ("tools", text, message + " cleared");

			foreach (string s in new string[] { value, "", null }) {
				text = s;
				call (leaveText, IntPtr.Zero, 0, IntPtr.Zero, ref text);
				Assert.AreEqual (s, text, message + " unchanged");
			}
		}

		[Test]
		public void RefStringParameter ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			CheckRefString (CallWithRefW, "LPWStr");
			CheckRefString (CallWithRefT, "LPTStr");
			CheckRefString (CallWithInOutRefW, "[In, Out] LPWStr");
		}

		[Test]
		public void InOutRefAnsiString ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			string text = "tools", received = null;
			PointerCallback read = delegate (IntPtr hwnd, int msg, IntPtr wParam, IntPtr cell) {
				received = Marshal.PtrToStringAnsi (Marshal.ReadIntPtr (cell));
				return IntPtr.Zero;
			};
			CallWithInOutRefA (read, IntPtr.Zero, 0, IntPtr.Zero, ref text);
			Assert.AreEqual ("tools", received, "#1");
			Assert.AreEqual ("tools", text, "#2");
		}

		static void CheckInRefString (RefStringCall call, string message)
		{
			string value = new string ("tools".ToCharArray ()), text = value;
			IntPtr other = Marshal.StringToCoTaskMemUni ("other");

			CheckCopiedString (call, value, message);

			call (writeText, IntPtr.Zero, 0, IntPtr.Zero, ref text);
			Assert.AreEqual ("tools", value, message + " managed string");
			Assert.AreSame (value, text, message + " written");

			PointerCallback replace = delegate (IntPtr hwnd, int msg, IntPtr wParam, IntPtr cell) {
				Marshal.WriteIntPtr (cell, other);
				return IntPtr.Zero;
			};
			call (replace, IntPtr.Zero, 0, IntPtr.Zero, ref text);
			Assert.AreSame (value, text, message + " replaced");
			Assert.AreEqual ("other", Marshal.PtrToStringUni (other), message + " not freed");
			Marshal.FreeCoTaskMem (other);

			text = null;
			call (leaveText, IntPtr.Zero, 0, IntPtr.Zero, ref text);
			Assert.IsNull (text, message + " null");
		}

		[Test]
		public void InRefStringParameter ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			CheckInRefString (CallWithInRefW, "LPWStr");
			CheckInRefString (CallWithInRefT, "LPTStr");
		}

		[Test]
		public void InRefStringToNative ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			string received = null;
			InRefStringCallback callback = delegate (IntPtr hwnd, int msg, IntPtr wParam, ref string text) {
				received = text;
				text = "changed";
				return IntPtr.Zero;
			};
			IntPtr native = Marshal.StringToCoTaskMemUni ("tools"), cell = native;
			CallWindowProcW (callback, IntPtr.Zero, 0, IntPtr.Zero, ref cell);
			Assert.AreEqual ("tools", received, "#1");
			Assert.AreEqual (native, cell, "#2");
			Assert.AreEqual ("tools", Marshal.PtrToStringUni (native), "#3");
			Marshal.FreeCoTaskMem (native);
			GC.KeepAlive (callback);
		}

		[Test]
		public void RefStringToNativeFreesOldString ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			// a block of this size leaves the address space when it is freed
			RefStringCallback callback = delegate (IntPtr hwnd, int msg, IntPtr wParam, ref string text) {
				text = "changed";
				return IntPtr.Zero;
			};
			string large = new string ('t', 0x400000);
			IntPtr native = Marshal.StringToCoTaskMemUni (large), cell = native;
			CallWindowProcW (callback, IntPtr.Zero, 0, IntPtr.Zero, ref cell);
			Assert.AreNotEqual (native, cell, "#1");
			Assert.IsTrue (IsBadReadPtr (native, (UIntPtr) 1), "#2");
			Assert.AreEqual ("changed", Marshal.PtrToStringUni (cell), "#3");
			Marshal.FreeCoTaskMem (cell);
			GC.KeepAlive (callback);
		}

		[Test]
		public void InOutRefStringToNative ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			string received = null;
			InOutRefStringCallback callback = delegate (IntPtr hwnd, int msg, IntPtr wParam, ref string text) {
				received = text;
				text = "changed";
				return IntPtr.Zero;
			};
			string large = new string ('t', 0x400000);
			IntPtr native = Marshal.StringToCoTaskMemUni (large), cell = native;
			CallWindowProcW (callback, IntPtr.Zero, 0, IntPtr.Zero, ref cell);
			Assert.IsTrue (IsBadReadPtr (native, (UIntPtr) 1), "#1");
			Assert.AreEqual (large, received, "#2");
			Assert.AreEqual ("changed", Marshal.PtrToStringUni (cell), "#3");
			Marshal.FreeCoTaskMem (cell);
			GC.KeepAlive (callback);
		}

		[Test]
		public void UnicodeStringCopiesAreFreed ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			// a block of this size leaves the address space when it is freed
			string large = new string ('t', 0x400000), text = large;
			GCHandle handle = GCHandle.Alloc (large, GCHandleType.Pinned);
			IntPtr copy = IntPtr.Zero;
			bool readable = false;
			PointerCallback look = delegate (IntPtr hwnd, int msg, IntPtr wParam, IntPtr cell) {
				copy = Marshal.ReadIntPtr (cell);
				readable = copy != handle.AddrOfPinnedObject () && !IsBadReadPtr (copy, (UIntPtr) 1);
				if (!readable)
					Marshal.WriteIntPtr (cell, IntPtr.Zero);
				return IntPtr.Zero;
			};

			CallWithRefW (look, IntPtr.Zero, 0, IntPtr.Zero, ref text);
			Assert.IsTrue (readable, "ref #1");
			Assert.IsTrue (IsBadReadPtr (copy, (UIntPtr) 1), "ref #2");

			CallWithStringsW (look, IntPtr.Zero, 0, IntPtr.Zero, new string[] { large });
			Assert.IsTrue (readable, "[In] array #1");
			Assert.IsTrue (IsBadReadPtr (copy, (UIntPtr) 1), "[In] array #2");

			CallWithPlainStringsW (look, IntPtr.Zero, 0, IntPtr.Zero, new string[] { large });
			Assert.IsTrue (readable, "array #1");
			Assert.IsTrue (IsBadReadPtr (copy, (UIntPtr) 1), "array #2");
			handle.Free ();
		}

		class StringMarshaler : ICustomMarshaler
		{
			public static ICustomMarshaler GetInstance (string cookie) { return new StringMarshaler (); }
			public object MarshalNativeToManaged (IntPtr native) { return Marshal.PtrToStringUni (native); }
			public IntPtr MarshalManagedToNative (object managed) { return Marshal.StringToCoTaskMemUni ((string) managed); }
			public void CleanUpNativeData (IntPtr native) { }
			public void CleanUpManagedData (object managed) { }
			public int GetNativeDataSize () { return -1; }
		}

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate IntPtr CustomRefStringCallback (IntPtr hwnd, int msg, IntPtr wParam, [In, Out, MarshalAs (UnmanagedType.CustomMarshaler, MarshalTypeRef = typeof (StringMarshaler))] ref string text);

		[DllImport ("user32")]
		static extern IntPtr CallWindowProcW (CustomRefStringCallback callback, IntPtr hwnd, int msg, IntPtr wParam, ref IntPtr text);

		[Test]
		public void InOutRefCustomStringToNative ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			string received = null;
			CustomRefStringCallback callback = delegate (IntPtr hwnd, int msg, IntPtr wParam, ref string text) {
				received = text;
				text = "changed";
				return IntPtr.Zero;
			};
			IntPtr native = Marshal.StringToCoTaskMemUni ("tools"), cell = native;
			CallWindowProcW (callback, IntPtr.Zero, 0, IntPtr.Zero, ref cell);
			Assert.AreEqual ("tools", received, "#1");
			Assert.AreEqual ("changed", Marshal.PtrToStringUni (cell), "#2");
			Marshal.FreeCoTaskMem (native);
			Marshal.FreeCoTaskMem (cell);
			GC.KeepAlive (callback);
		}

		[StructLayout (LayoutKind.Sequential)]
		struct StringPair
		{
			[MarshalAs (UnmanagedType.LPWStr)]
			public string First;
			[MarshalAs (UnmanagedType.LPWStr)]
			public string Second;

			public StringPair (string first, string second)
			{
				First = first;
				Second = second;
			}
		}

		[StructLayout (LayoutKind.Sequential)]
		class StringPairClass
		{
			[MarshalAs (UnmanagedType.LPWStr)]
			public string First;
			[MarshalAs (UnmanagedType.LPWStr)]
			public string Second;
		}

		[StructLayout (LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		class StringBase
		{
			public string Inherited;
		}

		[StructLayout (LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		class StringContainer : StringBase
		{
			public string Own;
			public StringPair Struct;
			public StringPairClass Class;
			[MarshalAs (UnmanagedType.ByValArray, SizeConst = 2)]
			public StringPair[] Array;
			[MarshalAs (UnmanagedType.BStr)]
			public string BStr;
		}

		static StringContainer CreateStringContainer (string value)
		{
			return new StringContainer {
				Inherited = value, Own = value, Struct = new StringPair (value, value), BStr = value,
				Class = new StringPairClass { First = value, Second = value },
				Array = new StringPair[] { new StringPair (value, value), new StringPair (value, null) }
			};
		}

		static void FillMemory (IntPtr ptr, int size, byte value)
		{
			for (int i = 0; i < size; i++)
				Marshal.WriteByte (ptr, i, value);
		}

		[StructLayout (LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		struct UnicodeCharArray
		{
			[MarshalAs (UnmanagedType.ByValArray, SizeConst = 8)]
			public char[] Array;
		}

		[StructLayout (LayoutKind.Sequential, CharSet = CharSet.Ansi)]
		struct AnsiCharArray
		{
			[MarshalAs (UnmanagedType.ByValArray, SizeConst = 8)]
			public char[] Array;
		}

		[StructLayout (LayoutKind.Sequential)]
		struct InterfaceArray
		{
			[MarshalAs (UnmanagedType.ByValArray, SizeConst = 8)]
			public ITestUnknown[] Array;
		}

		static void CheckNullArray (object structure, bool cleared, string message)
		{
			int size = Marshal.SizeOf (structure);
			IntPtr ptr = Marshal.AllocHGlobal (size + 128);
			try {
				FillMemory (ptr, size + 128, 0x11);
				Marshal.StructureToPtr (structure, ptr, false);
				for (int i = cleared ? 0 : size; i < size + 128; i++)
					Assert.AreEqual (i < size ? 0 : 0x11, Marshal.ReadByte (ptr, i), message + " " + i);
			} finally {
				Marshal.FreeHGlobal (ptr);
			}
		}

		static void CheckStringFields (IntPtr ptr, string expected, string message)
		{
			// Every string of StringContainer, except the null one at the end of the array
			var seen = new global::System.Collections.Generic.HashSet<IntPtr> ();
			for (int i = 0; i < 11; i++) {
				IntPtr field = Marshal.ReadIntPtr (ptr, i * IntPtr.Size);
				if (i == 9) {
					Assert.AreEqual (IntPtr.Zero, field, message + " null");
					continue;
				}
				Assert.IsTrue (seen.Add (field), message + " copy " + i);
				Assert.AreEqual (expected, Marshal.PtrToStringUni (field), message + " value " + i);
			}
		}

		[Test]
		public void StructureToPtrCopiesStrings ()
		{
			string value = new string ("tools".ToCharArray ());
			int size = Marshal.SizeOf (typeof (StringContainer));
			Assert.AreEqual (11 * IntPtr.Size, size, "#1");
			IntPtr ptr = Marshal.AllocHGlobal (size);
			try {
				FillMemory (ptr, size, 0x11);
				Marshal.StructureToPtr (CreateStringContainer (value), ptr, false);
				CheckStringFields (ptr, value, "#2");

				Marshal.WriteInt16 (Marshal.ReadIntPtr (ptr), 'X');
				Assert.AreEqual ("tools", value, "#3");
				var read = (StringContainer) Marshal.PtrToStructure (ptr, typeof (StringContainer));
				Assert.AreEqual ("Xools", read.Inherited, "#4");
				Assert.AreEqual ("tools", read.Class.Second, "#5");
				Assert.AreEqual ("tools", read.Array [1].First, "#6");

				Marshal.StructureToPtr (CreateStringContainer (value), ptr, true);
				CheckStringFields (ptr, value, "#7");

				Marshal.DestroyStructure (ptr, typeof (StringContainer));
				for (int i = 0; i < 11; i++)
					Assert.AreEqual (IntPtr.Zero, Marshal.ReadIntPtr (ptr, i * IntPtr.Size), "#8 " + i);
				Marshal.DestroyStructure (ptr, typeof (StringContainer));
			} finally {
				Marshal.FreeHGlobal (ptr);
			}
		}

		[Test]
		public void StructureToPtrNullEmbeddedFields ()
		{
			int size = Marshal.SizeOf (typeof (StringContainer));
			IntPtr ptr = Marshal.AllocHGlobal (size);
			try {
				FillMemory (ptr, size, 0x11);
				Marshal.StructureToPtr (new StringContainer (), ptr, false);
				for (int i = 0; i < 11; i++)
					Assert.AreEqual (IntPtr.Zero, Marshal.ReadIntPtr (ptr, i * IntPtr.Size), "#1 " + i);
				Marshal.DestroyStructure (ptr, typeof (StringContainer));

				var container = CreateStringContainer ("tools");
				container.Array = new StringPair [1];
				try {
					Marshal.StructureToPtr (container, ptr, false);
					Assert.Fail ("#2");
				} catch (ArgumentException) {
				}
			} finally {
				Marshal.FreeHGlobal (ptr);
			}
		}

		[Test]
		public void StructureToPtrNullArrays ()
		{
			CheckNullArray (new UnicodeCharArray (), true, "Unicode");
			CheckNullArray (new AnsiCharArray (), true, "Ansi");
		}

		[Test]
		public void StructureToPtrNullInterfaceArray ()
		{
			// Mono does not give the right size, so only check that nothing is written after it
			CheckNullArray (new InterfaceArray (), false, "Interface");
		}

		[DllImport ("user32", CharSet = CharSet.Unicode)]
		static extern IntPtr CallWindowProcW (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [Out] char[] text);

		[Test]
		public void OutUnicodeCharArrayKeepsItsContent ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			var text = new char[] { 'a', 'b', 'c' };
			PointerCallback callback = delegate (IntPtr hwnd, int msg, IntPtr wParam, IntPtr array) {
				Marshal.WriteInt16 (array, 'X');
				return IntPtr.Zero;
			};
			CallWindowProcW (callback, IntPtr.Zero, 0, IntPtr.Zero, text);
			Assert.AreEqual ("Xbc", new string (text));
		}

		[DllImport ("user32")]
		static extern IntPtr CallWindowProcW (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, ref StringPair pair);

		[DllImport ("user32")]
		static extern IntPtr CallWindowProcW (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [In, Out] StringPair[] pairs);

		[DllImport ("user32", EntryPoint = "CallWindowProcW")]
		static extern IntPtr CallWindowProcOut (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [Out] StringPair[] pairs);

		[DllImport ("user32", EntryPoint = "CallWindowProcW")]
		static extern IntPtr CallWindowProcOut (PointerCallback callback, IntPtr hwnd, int msg, IntPtr wParam, [Out] StringPairClass pair);

		[Test]
		public void StructureStringsAreCopiedForNativeCallee ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			string value = new string ("tools".ToCharArray ());
			string received = null;
			bool copied = false;

			PointerCallback replace = delegate (IntPtr hwnd, int msg, IntPtr wParam, IntPtr pair) {
				IntPtr first = Marshal.ReadIntPtr (pair), second = Marshal.ReadIntPtr (pair, IntPtr.Size);
				received = Marshal.PtrToStringUni (first) + "," + Marshal.PtrToStringUni (second);
				copied = first != second;
				if (copied) {
					Marshal.FreeCoTaskMem (first);
					Marshal.WriteInt16 (second, 'X');
				}
				Marshal.WriteIntPtr (pair, Marshal.StringToCoTaskMemUni ("new"));
				return IntPtr.Zero;
			};
			var argument = new StringPair (value, value);
			CallWindowProcW (replace, IntPtr.Zero, 0, IntPtr.Zero, ref argument);
			Assert.AreEqual ("tools,tools", received, "#1");
			Assert.IsTrue (copied, "#2");
			Assert.AreEqual ("new", argument.First, "#3");
			Assert.AreEqual ("Xools", argument.Second, "#4");
			Assert.AreEqual ("tools", value, "#5");

			var array = new StringPair[] { new StringPair (value, value) };
			CallWindowProcW (replace, IntPtr.Zero, 0, IntPtr.Zero, array);
			Assert.IsTrue (copied, "#6");
			Assert.AreEqual ("new", array [0].First, "#7");
			Assert.AreEqual ("Xools", array [0].Second, "#8");
			Assert.AreEqual ("tools", value, "#9");
		}

		[Test]
		public void OutStructureStringsAreNotPassedIn ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			IntPtr received = (IntPtr) 1;
			PointerCallback callback = delegate (IntPtr hwnd, int msg, IntPtr wParam, IntPtr pair) {
				received = Marshal.ReadIntPtr (pair);
				Marshal.WriteIntPtr (pair, IntPtr.Size, Marshal.StringToCoTaskMemUni ("new"));
				return IntPtr.Zero;
			};
			var array = new StringPair[] { new StringPair ("tools", "tools") };
			CallWindowProcOut (callback, IntPtr.Zero, 0, IntPtr.Zero, array);
			Assert.AreEqual (IntPtr.Zero, received, "#1");
			Assert.IsNull (array [0].First, "#2");
			Assert.AreEqual ("new", array [0].Second, "#3");

			received = (IntPtr) 1;
			var argument = new StringPairClass { First = "tools", Second = "tools" };
			CallWindowProcOut (callback, IntPtr.Zero, 0, IntPtr.Zero, argument);
			Assert.AreEqual (IntPtr.Zero, received, "#4");
			Assert.IsNull (argument.First, "#5");
			Assert.AreEqual ("new", argument.Second, "#6");
		}

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate IntPtr RefPairCallback (IntPtr hwnd, int msg, IntPtr wParam, ref StringPair pair);

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate IntPtr InPairCallback (IntPtr hwnd, int msg, IntPtr wParam, [In] ref StringPair pair);

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate IntPtr OutPairCallback (IntPtr hwnd, int msg, IntPtr wParam, out StringPair pair);

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate IntPtr InOutPairCallback (IntPtr hwnd, int msg, IntPtr wParam, [In, Out] StringPairClass pair);

		[DllImport ("user32")]
		static extern IntPtr CallWindowProcW (IntPtr callback, IntPtr hwnd, int msg, IntPtr wParam, [In, Out] IntPtr[] pair);

		[UnmanagedFunctionPointer (CallingConvention.StdCall)]
		delegate IntPtr InOutDelegateCallback (IntPtr hwnd, int msg, IntPtr wParam, [In, Out] PointerCallback inner);

		[DllImport ("user32")]
		static extern IntPtr CallWindowProcW (InOutDelegateCallback callback, IntPtr hwnd, int msg, IntPtr wParam, IntPtr inner);

		[Test]
		public void InOutDelegateToNative ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			PointerCallback inner = delegate { return (IntPtr) 5; };
			InOutDelegateCallback callback = delegate (IntPtr hwnd, int msg, IntPtr wParam, PointerCallback p) {
				return p (hwnd, msg, wParam, IntPtr.Zero);
			};
			Assert.AreEqual ((IntPtr) 5, CallWindowProcW (callback, IntPtr.Zero, 0, IntPtr.Zero, Marshal.GetFunctionPointerForDelegate (inner)));
			GC.KeepAlive (inner);
		}

		static IntPtr[] CallWithPair (Delegate callback, IntPtr first, IntPtr second)
		{
			var pair = new IntPtr[] { first, second };
			CallWindowProcW (Marshal.GetFunctionPointerForDelegate (callback), IntPtr.Zero, 0, IntPtr.Zero, pair);
			GC.KeepAlive (callback);
			return pair;
		}

		static IntPtr SetPair (IntPtr hwnd, int msg, IntPtr wParam, ref StringPair pair)
		{
			pair.Second = pair.First == null ? "tools" : null;
			pair.First = "tools";
			return IntPtr.Zero;
		}

		static IntPtr ChangePairClass (IntPtr hwnd, int msg, IntPtr wParam, [In, Out] StringPairClass pair)
		{
			pair.Second = pair.First == "old" ? "tools" : null;
			pair.First = "tools";
			return IntPtr.Zero;
		}

		static IntPtr ChangePair (IntPtr hwnd, int msg, IntPtr wParam, [In, Out] ref StringPair pair)
		{
			pair.Second = pair.First;
			return IntPtr.Zero;
		}

		[Test]
		public void StructureStringsAreCopiedForNativeCaller ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("CallWindowProc needs Windows.");

			string value = new string ("tools".ToCharArray ());

			IntPtr[] pair = CallWithPair (new OutPairCallback (delegate (IntPtr hwnd, int msg, IntPtr wParam, out StringPair p) {
				p = new StringPair (value, value);
				return IntPtr.Zero;
			}), IntPtr.Zero, IntPtr.Zero);
			Assert.AreNotEqual (pair [0], pair [1], "#1");
			CheckOwnedString (pair [0], value, "#2");
			CheckOwnedString (pair [1], value, "#3");

			pair = CallWithPair (new RefPairCallback (delegate (IntPtr hwnd, int msg, IntPtr wParam, ref StringPair p) {
				p = new StringPair (value, p.First == "old" ? value : null);
				return IntPtr.Zero;
			}), Marshal.StringToCoTaskMemUni ("old"), Marshal.StringToCoTaskMemUni ("old"));
			Assert.AreNotEqual (pair [0], pair [1], "#4");
			CheckOwnedString (pair [0], value, "#5");
			CheckOwnedString (pair [1], value, "#6");

			pair = CallWithPair (new InOutPairCallback (ChangePairClass), Marshal.StringToCoTaskMemUni ("old"), IntPtr.Zero);
			Assert.AreNotEqual (pair [0], pair [1], "#7");
			CheckOwnedString (pair [0], value, "#8");
			CheckOwnedString (pair [1], value, "#9");

			// [In, Out] on the managed method does not hide the strings of the caller
			pair = CallWithPair (new RefPairCallback (ChangePair), Marshal.StringToCoTaskMemUni ("tools"), IntPtr.Zero);
			Assert.AreNotEqual (pair [0], pair [1], "#10");
			CheckOwnedString (pair [0], value, "#11");
			CheckOwnedString (pair [1], value, "#12");

			// [In] : the structure still belongs to the caller
			IntPtr old = Marshal.StringToCoTaskMemUni ("old");
			pair = CallWithPair (new InPairCallback (delegate (IntPtr hwnd, int msg, IntPtr wParam, ref StringPair p) {
				p = new StringPair (value, value);
				return IntPtr.Zero;
			}), old, IntPtr.Zero);
			Assert.AreEqual (old, pair [0], "#13");
			Assert.AreEqual (IntPtr.Zero, pair [1], "#14");
			Assert.AreEqual ("old", Marshal.PtrToStringUni (old), "#15");

			// [Out] on the delegate : the structure of the caller has no value yet
			pair = CallWithPair (Delegate.CreateDelegate (typeof (OutPairCallback), typeof (MarshalTest).GetMethod ("SetPair", global::System.Reflection.BindingFlags.Static | global::System.Reflection.BindingFlags.NonPublic)), old, IntPtr.Zero);
			CheckOwnedString (pair [0], value, "#16");
			CheckOwnedString (pair [1], value, "#17");
			Assert.AreEqual ("old", Marshal.PtrToStringUni (old), "#18");
			Marshal.FreeCoTaskMem (old);
		}

		[DllImport ("oleaut32")]
		static extern int CreateErrorInfo (out IntPtr errorInfo);

		[DllImport ("oleaut32")]
		static extern int SetErrorInfo (int reserved, IntPtr errorInfo);

		[DllImport ("oleaut32")]
		static extern int GetErrorInfo (int reserved, out IntPtr errorInfo);

		[Test]
		public void PendingErrorInfoIsKept ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("COM needs Windows.");

			object obj = null;
			Assert.AreEqual (0, CreateBindCtxInOut (0, ref obj), "#1");
			IntPtr errorInfo, found;
			Assert.AreEqual (0, CreateErrorInfo (out errorInfo), "#2");
			Assert.AreEqual (0, SetErrorInfo (0, errorInfo), "#3");
			Assert.IsFalse (obj is global::System.Runtime.InteropServices.ComTypes.IStream, "#4");
			Marshal.ThrowExceptionForHR (0);
			Assert.IsNull (Marshal.GetExceptionForHR (1), "#4b");
			Assert.AreEqual (0, GetErrorInfo (0, out found), "#5");
			Assert.AreNotEqual (IntPtr.Zero, found, "#6");
			Marshal.Release (found);
			Marshal.Release (errorInfo);
		}

		[Test]
		public void WrapIUnknownWithComObject ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("COM needs Windows.");

			Assert.Throws<ArgumentNullException> (() => global::System.Runtime.Remoting.Services.EnterpriseServicesHelper.WrapIUnknownWithComObject (IntPtr.Zero), "#1");

			object obj = null;
			Assert.AreEqual (0, CreateBindCtxInOut (0, ref obj), "#2");
			IntPtr unknown = Marshal.GetIUnknownForObject (obj);
			try {
				object first = global::System.Runtime.Remoting.Services.EnterpriseServicesHelper.WrapIUnknownWithComObject (unknown);
				object second = global::System.Runtime.Remoting.Services.EnterpriseServicesHelper.WrapIUnknownWithComObject (unknown);
				Assert.IsTrue (Marshal.IsComObject (first), "#3");
				Assert.AreNotSame (first, second, "#4");
				Assert.AreNotSame (obj, first, "#5");
				Assert.AreEqual (0, Marshal.ReleaseComObject (first), "#6");
				// the others still work, and the object keeps its usual wrapper
				Assert.IsTrue (second is global::System.Runtime.InteropServices.ComTypes.IBindCtx, "#7");
				Assert.AreSame (obj, Marshal.GetObjectForIUnknown (unknown), "#8");
				Assert.AreEqual (0, Marshal.ReleaseComObject (second), "#9");
			} finally {
				Marshal.Release (unknown);
			}
		}
#endif
	}
#if !MOBILE
	[ComImport()]
	[Guid("AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA")]
	interface ITestDefault
	{
		void DoNothing ();
	}

	[ComImport()]
	[Guid("AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA")]
	[InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
	interface ITestDispatch
	{
		void DoNothing ();
	}

	[ComImport()]
	[Guid("AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA")]
	[InterfaceType(ComInterfaceType.InterfaceIsDual)]
	interface ITestDual
	{
		void DoNothing ();
	}

	[ComImport()]
	[Guid("AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	interface ITestUnknown
	{
		void DoNothing ();
	}

	[ComImport()]
	[Guid("AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA")]
	interface ITestInterface
	{
		void Method0 ();
		void Method1 ();
		void Method2 ();
		void Method3 ();
		void Method4 ();
		void Method5 ();
		void Method6 ();
		void Method7 ();
		void Method8 ();
		void Method9 ();
	}

	public class TestCoClass : ITestDispatch
	{
		public void DoNothing ()
		{
		}
	}

	[ProgId("CoClassWithProgId")]
	public class TestCoClassWithProgId : ITestDispatch
	{
		public void DoNothing ()
		{
		}
	}
#endif
}
