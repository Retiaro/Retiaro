//
// ECDsaCertificateExtensions.cs
//
// Authors:
//	Alexander Köplinger <alexander.koeplinger@xamarin.com>
//
// Copyright (C) 2016 Xamarin Inc (http://www.xamarin.com)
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

namespace System.Security.Cryptography.X509Certificates
{
	public static class ECDsaCertificateExtensions
	{
#if MONO_FEATURE_CNG
		const string EcPublicKeyOid = "1.2.840.10045.2.1";
		const string KeyUsageOid = "2.5.29.15";

		static bool IsECDsa (X509Certificate2 certificate)
		{
			if (certificate.GetKeyAlgorithm () != EcPublicKeyOid)
				return false;

			// A key that may only be used for a key agreement is not for ECDSA (RFC 5480, section 3).
			const X509KeyUsageFlags sign = X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation |
				X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign;
			foreach (X509Extension extension in certificate.Extensions) {
				if (extension.Oid.Value == KeyUsageOid) {
					var usages = ((X509KeyUsageExtension)extension).KeyUsages;
					return (usages & X509KeyUsageFlags.KeyAgreement) == 0 || (usages & sign) != 0;
				}
			}
			return true;
		}

		static ECParameters GetPublicParameters (X509Certificate2 certificate)
		{
			var parameters = new ECParameters ();
			parameters.Curve = GetCurve (certificate.GetKeyAlgorithmParameters ());

			// An uncompressed point (SEC 1, section 2.3.3).
			var point = certificate.GetPublicKey ();
			if (point.Length < 3 || point.Length % 2 == 0 || point [0] != 4)
				throw new CryptographicException ("The public key of the certificate is not valid.");
			int size = point.Length / 2;
			parameters.Q.X = new byte [size];
			parameters.Q.Y = new byte [size];
			Buffer.BlockCopy (point, 1, parameters.Q.X, 0, size);
			Buffer.BlockCopy (point, 1 + size, parameters.Q.Y, 0, size);
			return parameters;
		}

		static ECCurve GetCurve (byte[] encodedOid)
		{
			foreach (var curve in new[] { ECCurve.NamedCurves.nistP256, ECCurve.NamedCurves.nistP384, ECCurve.NamedCurves.nistP521 }) {
				if (CryptoConfig.EncodeOID (curve.Oid.Value).AsSpan ().SequenceEqual (encodedOid))
					return curve;
			}
			throw new PlatformNotSupportedException ("The elliptic curve of this certificate is not supported.");
		}

		static ECDsa Create (ECParameters parameters)
		{
			var ecdsa = new ECDsaCng ();
			ecdsa.ImportParameters (parameters);
			return ecdsa;
		}
#endif

		public static ECDsa GetECDsaPrivateKey (this X509Certificate2 certificate)
		{
			if (certificate == null)
				throw new ArgumentNullException (nameof (certificate));
#if MONO_FEATURE_CNG
			if (!certificate.HasPrivateKey || !IsECDsa (certificate))
				return null;

			var parameters = GetPublicParameters (certificate);
			parameters.D = certificate.Impl.GetECPrivateKey ();
			if (parameters.D == null)
				throw new CryptographicException ("The private key of the certificate cannot be read.");
			try {
				return Create (parameters);
			} finally {
				Array.Clear (parameters.D, 0, parameters.D.Length);
			}
#else
			throw new NotImplementedException ();
#endif
		}

		public static ECDsa GetECDsaPublicKey (this X509Certificate2 certificate)
		{
			if (certificate == null)
				throw new ArgumentNullException (nameof (certificate));
#if MONO_FEATURE_CNG
			return IsECDsa (certificate) ? Create (GetPublicParameters (certificate)) : null;
#else
			throw new NotImplementedException ();
#endif
		}

		public static X509Certificate2 CopyWithPrivateKey (this X509Certificate2 certificate, ECDsa privateKey)
		{
			if (certificate == null)
				throw new ArgumentNullException (nameof (certificate));
			if (privateKey == null)
				throw new ArgumentNullException (nameof (privateKey));
#if MONO_FEATURE_CNG
			if (certificate.HasPrivateKey)
				throw new InvalidOperationException ("The certificate already has an associated private key.");
			if (!IsECDsa (certificate))
				throw new ArgumentException ("The provided key does not match the public key algorithm for this certificate.");

			var d = privateKey.ExportParameters (true).D;
			try {
				var impl = certificate.Impl.CopyWithECPrivateKey (d);
				if (impl == null)
					throw new ArgumentException ("The provided key does not match the public key for this certificate.", nameof (privateKey));
				return (X509Certificate2)impl.CreateCertificate ();
			} finally {
				Array.Clear (d, 0, d.Length);
			}
#else
			throw new NotImplementedException ();
#endif
		}
	}
}
