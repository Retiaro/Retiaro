//
// CngLightup for the reference source of System.IdentityModel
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

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace System.IdentityModel
{
	// The callers dispose the keys, and the certificate keeps its own.
	static class CngLightup
	{
		internal static RSA GetRSAPublicKey (X509Certificate2 certificate)
		{
			RSA key = RSACertificateExtensions.GetRSAPublicKey (certificate);
			if (key == null)
				return null;
			var copy = new RSACryptoServiceProvider ();
			copy.ImportParameters (key.ExportParameters (false));
			return copy;
		}

		internal static RSA GetRSAPrivateKey (X509Certificate2 certificate)
		{
			return RSACertificateExtensions.GetRSAPrivateKey (certificate);
		}

		internal static DSA GetDSAPublicKey (X509Certificate2 certificate)
		{
			var key = certificate.PublicKey.Key as DSA;
			if (key == null)
				return null;
			var copy = new DSACryptoServiceProvider ();
			copy.ImportParameters (key.ExportParameters (false));
			return copy;
		}

		internal static DSA GetDSAPrivateKey (X509Certificate2 certificate)
		{
			return new X509Certificate2 (certificate).PrivateKey as DSA;
		}

		internal static ECDsa GetECDsaPrivateKey (X509Certificate2 certificate)
		{
			return ECDsaCertificateExtensions.GetECDsaPrivateKey (certificate);
		}

		internal static byte [] OaepSha1Encrypt (RSA rsa, byte [] data)
		{
			return rsa.Encrypt (data, RSAEncryptionPadding.OaepSHA1);
		}

		internal static byte [] OaepSha1Decrypt (RSA rsa, byte [] data)
		{
			return rsa.Decrypt (data, RSAEncryptionPadding.OaepSHA1);
		}
	}
}
