//
// X509CertificateImplBtls.cs
//
// Author:
//       Martin Baulig <martin.baulig@xamarin.com>
//
// Copyright (c) 2016 Xamarin Inc. (http://www.xamarin.com)
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.
#if MONO_FEATURE_BTLS
#if MONO_SECURITY_ALIAS
extern alias MonoSecurity;
#endif

#if MONO_SECURITY_ALIAS
using MX = MonoSecurity::Mono.Security.X509;
using MonoSecurity::Mono.Security.Cryptography;
using MonoSecurity::Mono.Security.Authenticode;
#else
using MX = Mono.Security.X509;
using Mono.Security.Cryptography;
using Mono.Security.Authenticode;
#endif

using System;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Mono.Btls
{
	class X509CertificateImplBtls : X509Certificate2ImplUnix
	{
		MonoBtlsX509 x509;
		MonoBtlsKey nativePrivateKey;
		X509CertificateImplCollection intermediateCerts;
		PublicKey publicKey;
		X509KeyStorageFlags keyStorageFlags;

		const int ERROR_INVALID_PASSWORD = 86;
		const int CRYPT_E_NO_MATCH = unchecked ((int)0x80092009);

		internal X509CertificateImplBtls ()
		{
		}

		internal X509CertificateImplBtls (MonoBtlsX509 x509)
		{
			this.x509 = x509.Copy ();
		}

		X509CertificateImplBtls (X509CertificateImplBtls other)
			: base (other)
		{
			keyStorageFlags = other.keyStorageFlags;
			x509 = other.x509 != null ? other.x509.Copy () : null;
			nativePrivateKey = other.nativePrivateKey != null ? other.nativePrivateKey.Copy () : null;
			if (other.intermediateCerts != null)
				intermediateCerts = other.intermediateCerts.Clone ();
		}

		internal X509CertificateImplBtls (byte[] data, MonoBtlsX509Format format)
		{
			x509 = MonoBtlsX509.LoadFromData (data, format);
		}

#if MX_WINCRYPTO
		internal X509CertificateImplBtls (SafeCertContextHandle context)
			: base (context)
		{
			x509 = MonoBtlsX509.LoadFromData (CAPI.GetEncodedCertificate (context.DangerousGetHandle ()), MonoBtlsX509Format.DER);
		}
#endif

		internal X509CertificateImplBtls (byte[] data, SafePasswordHandle password, X509KeyStorageFlags keyStorageFlags)
		{
			this.keyStorageFlags = keyStorageFlags;

			if (ImportPkcs12 (data, password))
				return;

			// The password, if there is one, is of no use for the other formats.
			try {
				Import (data);
			} catch (Exception e) {
				try {
					ImportAuthenticode (data);
				} catch {
					string msg = Locale.GetText ("Unable to decode certificate.");
					// inner exception is the original (not second) exception
					throw new CryptographicException (msg, e);
				}
			}
		}

		public override bool IsValid {
			get { return x509 != null && x509.IsValid; }
		}

		public override IntPtr Handle {
#if MX_WINCRYPTO
			get { return CertContext.DangerousGetHandle (); }
#else
			get { return x509.Handle.DangerousGetHandle (); }
#endif
		}

		public override IntPtr GetNativeAppleCertificate ()
		{
			return IntPtr.Zero;
		}

		internal MonoBtlsX509 X509 {
			get {
				ThrowIfContextInvalid ();
				return x509;
			}
		}

		internal MonoBtlsKey NativePrivateKey {
			get {
				ThrowIfContextInvalid ();
#if MX_WINCRYPTO
				if (nativePrivateKey == null && HasSavedPrivateKey) {
					var blob = CAPI.ExportPrivateKey (CertContext);
					try {
						using (var rsa = new RSACryptoServiceProvider ()) {
							rsa.PersistKeyInCsp = false;
							rsa.ImportCspBlob (blob);
							nativePrivateKey = MonoBtlsKey.CreateFromRSAPrivateKey (rsa);
						}
					} finally {
						Array.Clear (blob, 0, blob.Length);
					}
				}
#endif
				return nativePrivateKey;
			}
		}

#if MX_WINCRYPTO
		internal override void SavePrivateKey ()
		{
			if (nativePrivateKey == null || HasSavedPrivateKey || (keyStorageFlags & X509KeyStorageFlags.PersistKeySet) == 0)
				return;
			if (!nativePrivateKey.IsRsa)
				throw new PlatformNotSupportedException ("Only an RSA private key can be saved in a key container.");

			using (var key = GetRSAPrivateKey ())
			using (var rsa = new RSACryptoServiceProvider ()) {
				rsa.PersistKeyInCsp = false;
				rsa.ImportParameters (key.ExportParameters (true));
				var blob = rsa.ExportCspBlob (true);
				try {
					CAPI.SavePrivateKey (CertContext, blob, keyStorageFlags);
				} finally {
					Array.Clear (blob, 0, blob.Length);
				}
			}
		}
#endif

		public override X509CertificateImpl Clone ()
		{
			ThrowIfContextInvalid ();
			return new X509CertificateImplBtls (this);
		}

		public override bool Equals (X509CertificateImpl other, out bool result)
		{
			var otherBoringImpl = other as X509CertificateImplBtls;
			if (otherBoringImpl == null) {
				result = false;
				return false;
			}

			result = MonoBtlsX509.Compare (X509, otherBoringImpl.X509) == 0;
			return true;
		}

		protected override byte[] GetRawCertData ()
		{
			ThrowIfContextInvalid ();
			return X509.GetRawData (MonoBtlsX509Format.DER);
		}

		internal override X509CertificateImplCollection IntermediateCertificates {
			get { return intermediateCerts; }
		}

		protected override void Dispose (bool disposing)
		{
			if (x509 != null) {
				x509.Dispose ();
				x509 = null;
			}
			base.Dispose (disposing);
		}

#region X509Certificate2Impl

		internal override X509Certificate2Impl FallbackImpl => throw new InvalidOperationException ();

#if MX_WINCRYPTO
		public override bool HasPrivateKey => nativePrivateKey != null || HasSavedPrivateKey;
#else
		public override bool HasPrivateKey => nativePrivateKey != null;
#endif

		public override AsymmetricAlgorithm PrivateKey {
			get { return GetRSAPrivateKey (); }
			set {
				if (nativePrivateKey != null)
					nativePrivateKey.Dispose ();
				try {
					// FIXME: there doesn't seem to be a public API to check whether it actually
					//        contains a private key (apart from RSAManaged.PublicOnly).
					if (value != null)
						nativePrivateKey = MonoBtlsKey.CreateFromRSAPrivateKey ((RSA)value);
				} catch {
					nativePrivateKey = null;
				}
			}
		}

		public override RSA GetRSAPrivateKey ()
		{
			var key = NativePrivateKey;
			if (key == null || !key.IsRsa)
				return null;
			var bytes = key.GetBytes (true);
			return PKCS8.PrivateKeyInfo.DecodeRSA (bytes);
		}

		public override byte[] GetECPrivateKey ()
		{
			return NativePrivateKey?.GetECPrivateKey ();
		}

		public override X509CertificateImpl CopyWithECPrivateKey (byte[] privateKey)
		{
			using (var publicKey = X509.GetPublicKey ()) {
				var key = MonoBtlsKey.CreateFromECPrivateKey (publicKey, privateKey);
				if (key == null)
					return null;
				var copy = (X509CertificateImplBtls)Clone ();
				copy.nativePrivateKey = key;
				return copy;
			}
		}

		public override DSA GetDSAPrivateKey ()
		{
			throw new PlatformNotSupportedException ();
		}

		public override PublicKey PublicKey {
			get {
				ThrowIfContextInvalid ();
				if (publicKey == null) {
					var keyAsn = X509.GetPublicKeyAsn1 ();
					var keyParamAsn = X509.GetPublicKeyParameters ();
					publicKey = new PublicKey (keyAsn.Oid, keyParamAsn, keyAsn);
				}
				return publicKey;
			}
		}

		void Import (byte[] data)
		{
			if (data != null) {
				// Does it look like PEM?
				if ((data.Length > 0) && (data [0] != 0x30))
					x509 = MonoBtlsX509.LoadFromData (data, MonoBtlsX509Format.PEM);
				else
					x509 = MonoBtlsX509.LoadFromData (data, MonoBtlsX509Format.DER);
			}
		}

		// Reads every certificate of a PKCS#12 file, each one with its private key.  Returns null if the data
		// is something else.
		static X509CertificateImplBtls[] ReadPkcs12 (byte[] data, SafePasswordHandle password, X509KeyStorageFlags keyStorageFlags)
		{
			using (var pkcs12 = new MonoBtlsPkcs12 ())
			using (var none = new SafePasswordHandle ((string)null)) {
				switch (pkcs12.Import (data, password == null || password.IsInvalid ? none : password)) {
				case MonoBtlsPkcs12.ImportResult.Ok:
					break;
				case MonoBtlsPkcs12.ImportResult.BadPassword:
					throw new CryptographicException (ERROR_INVALID_PASSWORD);
				case MonoBtlsPkcs12.ImportResult.NotSupported:
					throw new CryptographicException (Locale.GetText ("The PKCS#12 file uses an algorithm that is not supported."));
				default:
					return null;
				}

				var certs = new X509CertificateImplBtls [pkcs12.Count];
				for (int i = 0; i < certs.Length; i++) {
					certs [i] = new X509CertificateImplBtls ();
					certs [i].x509 = pkcs12.GetCertificate (i);
					certs [i].nativePrivateKey = pkcs12.GetPrivateKey (i);
					certs [i].keyStorageFlags = keyStorageFlags;
				}
				return certs;
			}
		}

		bool ImportPkcs12 (byte[] data, SafePasswordHandle password)
		{
			var certs = ReadPkcs12 (data, password, keyStorageFlags);
			if (certs == null)
				return false;
			if (certs.Length == 0)
				throw new CryptographicException (CRYPT_E_NO_MATCH);

			// Like .NET Framework, take the last certificate that has a private key.
			int main = Array.FindLastIndex (certs, c => c.nativePrivateKey != null);
			if (main < 0)
				main = certs.Length - 1;

			x509 = certs [main].x509;
			nativePrivateKey = certs [main].nativePrivateKey;
			certs [main].x509 = null;
			certs [main].nativePrivateKey = null;
			if (certs.Length > 1) {
				intermediateCerts = new X509CertificateImplCollection ();
				for (int i = 0; i < certs.Length; i++) {
					if (i != main)
						intermediateCerts.Add (certs [i], true);
				}
			}
			return true;
		}

		internal static X509Certificate2Impl[] ImportCollection (byte[] data, SafePasswordHandle password, X509KeyStorageFlags keyStorageFlags)
		{
			X509Certificate2Impl[] certs = ReadPkcs12 (data, password, keyStorageFlags);
			if (certs == null)
				return new X509Certificate2Impl[] { new X509CertificateImplBtls (data, password, keyStorageFlags) };

			// .NET Framework gives the certificates in this order.
			Array.Reverse (certs);
			return certs;
		}

		void ImportAuthenticode (byte[] data)
		{
			if (data != null) {
				AuthenticodeDeformatter ad = new AuthenticodeDeformatter (data);
				Import (ad.SigningCertificate.RawData);
			}
		}

		public override bool Verify (X509Certificate2 thisCertificate)
		{
			using (var chain = new MonoBtlsX509Chain ()) {
				chain.AddCertificate (x509.Copy ());
				if (intermediateCerts != null) {
					for (int i = 0; i < intermediateCerts.Count; i++) {
						var intermediate = (X509CertificateImplBtls)intermediateCerts [i];
						chain.AddCertificate (intermediate.x509.Copy ());
					}
				}
				return MonoBtlsProvider.ValidateCertificate (chain, null);
			}
		}

		public override void Reset ()
		{
			if (x509 != null) {
				x509.Dispose ();
				x509 = null;
			}
			if (nativePrivateKey != null) {
				nativePrivateKey.Dispose ();
				nativePrivateKey = null;
			}
			publicKey = null;
			intermediateCerts = null;
			base.Reset ();
		}

#endregion
	}
}
#endif
