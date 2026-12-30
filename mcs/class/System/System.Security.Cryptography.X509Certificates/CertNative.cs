//
// CertNative.cs - the part of CryptoAPI that System.dll needs for certificates and their stores
//
// Permission is hereby granted, free of charge, to any person obtaining
// a copy of this software and associated documentation files (the
// "Software"), to deal in the Software without restriction, including
// without limitation the rights to use, copy, modify, merge, publish,
// distribute, sublicense, and/or sell copies of the Software, and to
// permit persons to whom the Software is furnished to do so, subject to
// the following conditions:
// 
// The above copyright notice and this permission notice shall be
// included in all copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
// MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
// NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE
// LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION
// OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION
// WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
//

using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace System.Security.Cryptography.X509Certificates
{
	sealed class SafeCertContextHandle : SafeHandleZeroOrMinusOneIsInvalid
	{
		SafeCertContextHandle ()
			: base (true)
		{
		}

		internal static SafeCertContextHandle InvalidHandle => new SafeCertContextHandle ();

		protected override bool ReleaseHandle ()
		{
			return CAPI.CertFreeCertificateContext (handle);
		}
	}

	sealed class SafeCertStoreHandle : SafeHandleZeroOrMinusOneIsInvalid
	{
		SafeCertStoreHandle ()
			: base (true)
		{
		}

		internal static SafeCertStoreHandle InvalidHandle => new SafeCertStoreHandle ();

		protected override bool ReleaseHandle ()
		{
			return CAPI.CertCloseStore (handle, 0);
		}
	}

	static class X509Utils
	{
		internal static uint MapX509StoreFlags (StoreLocation location, OpenFlags flags)
		{
			uint ret = location == StoreLocation.LocalMachine ? CAPI.CERT_SYSTEM_STORE_LOCAL_MACHINE : CAPI.CERT_SYSTEM_STORE_CURRENT_USER;

			if ((flags & OpenFlags.MaxAllowed) != 0)
				ret |= CAPI.CERT_STORE_MAXIMUM_ALLOWED_FLAG;
			else if ((flags & OpenFlags.ReadWrite) == 0)
				ret |= CAPI.CERT_STORE_READONLY_FLAG;
			if ((flags & OpenFlags.OpenExistingOnly) != 0)
				ret |= CAPI.CERT_STORE_OPEN_EXISTING_FLAG;
			if ((flags & OpenFlags.IncludeArchived) != 0)
				ret |= CAPI.CERT_STORE_ENUM_ARCHIVED_FLAG;
			return ret;
		}

		internal static X509Certificate2Collection GetCertificates (SafeCertStoreHandle store)
		{
			var certificates = new X509Certificate2Collection ();
			IntPtr context = IntPtr.Zero;

			// Each call frees the previous context.
			while ((context = CAPI.CertEnumCertificatesInStore (store, context)) != IntPtr.Zero) {
				try {
					certificates.Add (new X509Certificate2 (context));
				} catch (Mono.Btls.MonoBtlsException) {
					// One certificate that cannot be read must not hide the others.
				}
			}
			return certificates;
		}
	}

	static class CAPI
	{
		internal const uint X509_ASN_ENCODING = 1;
		internal const uint PKCS_7_ASN_ENCODING = 0x10000;

		internal const int CERT_STORE_PROV_SYSTEM = 10;
		internal const uint CERT_STORE_ENUM_ARCHIVED_FLAG = 0x200;
		internal const uint CERT_STORE_MAXIMUM_ALLOWED_FLAG = 0x1000;
		internal const uint CERT_STORE_OPEN_EXISTING_FLAG = 0x4000;
		internal const uint CERT_STORE_READONLY_FLAG = 0x8000;
		internal const uint CERT_SYSTEM_STORE_CURRENT_USER = 0x10000;
		internal const uint CERT_SYSTEM_STORE_LOCAL_MACHINE = 0x20000;
		internal const uint CERT_STORE_CTRL_AUTO_RESYNC = 4;
		internal const uint CERT_STORE_ADD_REPLACE_EXISTING_INHERIT_PROPERTIES = 5;
		internal const uint CERT_FIND_EXISTING = 0xd0000;

		internal const uint CERT_KEY_PROV_INFO_PROP_ID = 2;
		internal const uint CERT_FRIENDLY_NAME_PROP_ID = 11;
		internal const uint CERT_ARCHIVED_PROP_ID = 19;

		internal const uint CRYPT_EXPORTABLE = 1;
		internal const uint CRYPT_NEWKEYSET = 8;
		internal const uint CRYPT_DELETEKEYSET = 0x10;
		internal const uint CRYPT_MACHINE_KEYSET = 0x20;
		internal const uint CRYPT_SILENT = 0x40;
		internal const uint PROV_RSA_FULL = 1;
		internal const uint AT_KEYEXCHANGE = 1;
		internal const uint PRIVATEKEYBLOB = 7;
		internal const string MS_ENHANCED_PROV = "Microsoft Enhanced Cryptographic Provider v1.0";

		[StructLayout (LayoutKind.Sequential)]
		internal struct CERT_CONTEXT
		{
			internal uint dwCertEncodingType;
			internal IntPtr pbCertEncoded;
			internal int cbCertEncoded;
			internal IntPtr pCertInfo;
			internal IntPtr hCertStore;
		}

		[StructLayout (LayoutKind.Sequential)]
		internal struct CRYPT_DATA_BLOB
		{
			internal int cbData;
			internal IntPtr pbData;
		}

		[StructLayout (LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		internal struct CRYPT_KEY_PROV_INFO
		{
			internal string pwszContainerName;
			internal string pwszProvName;
			internal uint dwProvType;
			internal uint dwFlags;
			internal uint cProvParam;
			internal IntPtr rgProvParam;
			internal uint dwKeySpec;
		}

		[DllImport ("crypt32", SetLastError = true)]
		internal static extern SafeCertContextHandle CertCreateCertificateContext (uint encodingType, byte[] data, int length);

		[DllImport ("crypt32")]
		internal static extern SafeCertContextHandle CertDuplicateCertificateContext (IntPtr context);

		[DllImport ("crypt32")]
		internal static extern bool CertFreeCertificateContext (IntPtr context);

		[DllImport ("crypt32", SetLastError = true)]
		internal static extern bool CertGetCertificateContextProperty (SafeCertContextHandle context, uint id, IntPtr data, ref int length);

		[DllImport ("crypt32", SetLastError = true)]
		internal static extern bool CertSetCertificateContextProperty (SafeCertContextHandle context, uint id, uint flags, IntPtr data);

		[DllImport ("crypt32", SetLastError = true)]
		internal static extern bool CertSetCertificateContextProperty (SafeCertContextHandle context, uint id, uint flags, ref CRYPT_DATA_BLOB data);

		[DllImport ("crypt32", SetLastError = true)]
		internal static extern bool CertSetCertificateContextProperty (SafeCertContextHandle context, uint id, uint flags, ref CRYPT_KEY_PROV_INFO data);

		[DllImport ("crypt32", SetLastError = true, CharSet = CharSet.Unicode)]
		internal static extern SafeCertStoreHandle CertOpenStore (IntPtr provider, uint encodingType, IntPtr cryptProv, uint flags, string name);

		[DllImport ("crypt32")]
		internal static extern SafeCertStoreHandle CertDuplicateStore (IntPtr store);

		[DllImport ("crypt32")]
		internal static extern bool CertCloseStore (IntPtr store, uint flags);

		[DllImport ("crypt32", SetLastError = true)]
		internal static extern bool CertControlStore (SafeCertStoreHandle store, uint flags, uint type, IntPtr parameter);

		[DllImport ("crypt32", SetLastError = true)]
		internal static extern IntPtr CertEnumCertificatesInStore (SafeCertStoreHandle store, IntPtr previous);

		[DllImport ("crypt32", SetLastError = true)]
		internal static extern IntPtr CertEnumCRLsInStore (IntPtr store, IntPtr previous);

		[DllImport ("crypt32", SetLastError = true)]
		internal static extern bool CertAddCertificateContextToStore (SafeCertStoreHandle store, SafeCertContextHandle context, uint disposition, SafeCertContextHandle result);

		[DllImport ("crypt32", SetLastError = true)]
		internal static extern SafeCertContextHandle CertFindCertificateInStore (SafeCertStoreHandle store, uint encodingType, uint flags, uint type, IntPtr parameter, SafeCertContextHandle previous);

		// This always frees the context.
		[DllImport ("crypt32", SetLastError = true)]
		internal static extern bool CertDeleteCertificateFromStore (SafeCertContextHandle context);

		[DllImport ("advapi32", SetLastError = true, CharSet = CharSet.Unicode)]
		internal static extern bool CryptAcquireContext (out IntPtr provider, string container, string providerName, uint type, uint flags);

		[DllImport ("advapi32")]
		internal static extern bool CryptReleaseContext (IntPtr provider, uint flags);

		[DllImport ("advapi32", SetLastError = true)]
		internal static extern bool CryptGetUserKey (IntPtr provider, uint keySpec, out IntPtr key);

		[DllImport ("advapi32", SetLastError = true)]
		internal static extern bool CryptImportKey (IntPtr provider, byte[] data, int length, IntPtr publicKey, uint flags, out IntPtr key);

		[DllImport ("advapi32", SetLastError = true)]
		internal static extern bool CryptExportKey (IntPtr key, IntPtr exportKey, uint type, uint flags, byte[] data, ref int length);

		[DllImport ("advapi32")]
		internal static extern bool CryptDestroyKey (IntPtr key);

		internal static CryptographicException GetLastError ()
		{
			return new CryptographicException (Marshal.GetLastWin32Error ());
		}

		// The beginning of a CRL_CONTEXT is the same.
		internal static byte[] GetEncodedCertificate (IntPtr context)
		{
			var info = (CERT_CONTEXT)Marshal.PtrToStructure (context, typeof (CERT_CONTEXT));
			var data = new byte [info.cbCertEncoded];
			Marshal.Copy (info.pbCertEncoded, data, 0, data.Length);
			return data;
		}

		internal static bool HasProperty (SafeCertContextHandle context, uint id)
		{
			int length = 0;
			return CertGetCertificateContextProperty (context, id, IntPtr.Zero, ref length);
		}

		internal static string GetFriendlyName (SafeCertContextHandle context)
		{
			int length = 0;
			if (!CertGetCertificateContextProperty (context, CERT_FRIENDLY_NAME_PROP_ID, IntPtr.Zero, ref length))
				return string.Empty;

			IntPtr data = Marshal.AllocHGlobal (length);
			try {
				if (!CertGetCertificateContextProperty (context, CERT_FRIENDLY_NAME_PROP_ID, data, ref length))
					return string.Empty;
				return Marshal.PtrToStringUni (data, length / 2).TrimEnd ('\0');
			} finally {
				Marshal.FreeHGlobal (data);
			}
		}

		internal static void SetFriendlyName (SafeCertContextHandle context, string name)
		{
			bool ret;
			if (name == null) {
				ret = CertSetCertificateContextProperty (context, CERT_FRIENDLY_NAME_PROP_ID, 0, IntPtr.Zero);
			} else {
				var blob = new CRYPT_DATA_BLOB ();
				blob.pbData = Marshal.StringToHGlobalUni (name);
				blob.cbData = 2 * (name.Length + 1);
				ret = CertSetCertificateContextProperty (context, CERT_FRIENDLY_NAME_PROP_ID, 0, ref blob);
				if (!ret) {
					var error = GetLastError ();
					Marshal.FreeHGlobal (blob.pbData);
					throw error;
				}
				Marshal.FreeHGlobal (blob.pbData);
			}
			if (!ret)
				throw GetLastError ();
		}

		internal static void SetArchived (SafeCertContextHandle context, bool archived)
		{
			var empty = new CRYPT_DATA_BLOB ();
			if (!(archived ? CertSetCertificateContextProperty (context, CERT_ARCHIVED_PROP_ID, 0, ref empty)
			      : CertSetCertificateContextProperty (context, CERT_ARCHIVED_PROP_ID, 0, IntPtr.Zero)))
				throw GetLastError ();
		}

		// Reads the RSA private key that a certificate points to.
		internal static byte[] ExportPrivateKey (SafeCertContextHandle context)
		{
			CRYPT_KEY_PROV_INFO info;
			int length = 0;
			if (!CertGetCertificateContextProperty (context, CERT_KEY_PROV_INFO_PROP_ID, IntPtr.Zero, ref length))
				throw GetLastError ();
			IntPtr data = Marshal.AllocHGlobal (length);
			try {
				if (!CertGetCertificateContextProperty (context, CERT_KEY_PROV_INFO_PROP_ID, data, ref length))
					throw GetLastError ();
				info = (CRYPT_KEY_PROV_INFO)Marshal.PtrToStructure (data, typeof (CRYPT_KEY_PROV_INFO));
			} finally {
				Marshal.FreeHGlobal (data);
			}

			if (info.dwProvType == 0)
				throw new PlatformNotSupportedException ("The private key of this certificate is in a CNG key storage provider, which is not supported.");

			IntPtr provider, key = IntPtr.Zero;
			if (!CryptAcquireContext (out provider, info.pwszContainerName, info.pwszProvName, info.dwProvType, (info.dwFlags & CRYPT_MACHINE_KEYSET) | CRYPT_SILENT))
				throw GetLastError ();
			try {
				if (!CryptGetUserKey (provider, info.dwKeySpec, out key) ||
				    !CryptExportKey (key, IntPtr.Zero, PRIVATEKEYBLOB, 0, null, ref length))
					throw GetLastError ();
				var blob = new byte [length];
				if (!CryptExportKey (key, IntPtr.Zero, PRIVATEKEYBLOB, 0, blob, ref length))
					throw GetLastError ();
				return blob;
			} finally {
				if (key != IntPtr.Zero)
					CryptDestroyKey (key);
				CryptReleaseContext (provider, 0);
			}
		}

		// Saves an RSA private key in a new key container, and makes the certificate point to it.
		internal static void SavePrivateKey (SafeCertContextHandle context, byte[] blob, X509KeyStorageFlags flags)
		{
			var info = new CRYPT_KEY_PROV_INFO ();
			info.pwszContainerName = Guid.NewGuid ().ToString ("B").ToUpperInvariant ();
			info.pwszProvName = MS_ENHANCED_PROV;
			info.dwProvType = PROV_RSA_FULL;
			info.dwFlags = (flags & X509KeyStorageFlags.MachineKeySet) != 0 ? CRYPT_MACHINE_KEYSET : 0;
			info.dwKeySpec = AT_KEYEXCHANGE;

			// A key container has one key for exchange and one key for signature.
			BitConverter.GetBytes (0xa400).CopyTo (blob, 4);	// CALG_RSA_KEYX

			IntPtr provider, key;
			if (!CryptAcquireContext (out provider, info.pwszContainerName, info.pwszProvName, info.dwProvType, info.dwFlags | CRYPT_NEWKEYSET | CRYPT_SILENT))
				throw GetLastError ();

			CryptographicException error = null;
			if (!CryptImportKey (provider, blob, blob.Length, IntPtr.Zero, (flags & X509KeyStorageFlags.Exportable) != 0 ? CRYPT_EXPORTABLE : 0, out key))
				error = GetLastError ();
			else
				CryptDestroyKey (key);
			CryptReleaseContext (provider, 0);

			if (error == null && !CertSetCertificateContextProperty (context, CERT_KEY_PROV_INFO_PROP_ID, 0, ref info))
				error = GetLastError ();
			if (error != null) {
				CryptAcquireContext (out provider, info.pwszContainerName, info.pwszProvName, info.dwProvType, info.dwFlags | CRYPT_DELETEKEYSET | CRYPT_SILENT);
				throw error;
			}
		}
	}
}
