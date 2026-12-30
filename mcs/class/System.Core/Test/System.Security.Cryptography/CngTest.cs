//
// CngTest.cs - unit tests for the classes that use CNG keys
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

using System;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

using NUnit.Framework;

namespace MonoTests.System.Security.Cryptography {

	[TestFixture]
	public class CngTest {

		static readonly byte[] sample = Encoding.ASCII.GetBytes ("sample");

		static byte[] Hex (string s)
		{
			return Enumerable.Range (0, s.Length / 2).Select (i => Convert.ToByte (s.Substring (2 * i, 2), 16)).ToArray ();
		}

		static string Hex (byte[] data)
		{
			return BitConverter.ToString (data).Replace ("-", "").ToLowerInvariant ();
		}

		static ECParameters P256 (string x, string y, string d)
		{
			return new ECParameters {
				Curve = ECCurve.NamedCurves.nistP256,
				Q = new ECPoint { X = Hex (x), Y = Hex (y) },
				D = d != null ? Hex (d) : null
			};
		}

		// RFC 6979, A.2.5
		const string RfcX = "60fed4ba255a9d31c961eb74c6356d68c049b8923b61fa6ce669622e60f29fb6";
		const string RfcY = "7903fe1008b8bc99a41ae9e95628bc64f2f1b20c2d7e9f5177a3c294d4462299";
		const string RfcD = "c9afa9d845ba75166b5c215767b1d6934e50c3db36e89b127b8a622b120f6721";
		const string RfcSignature = "efd48b2aacb6a8fd1140dd9cd45e81d69d2c877b56aaf991c34d0ea84eaf3716" +
			"f7cb1c942d657c41d436c7a1b6e29f65f3e900dbb9aff4064dc4ab2f843acda8";

		[Test]
		public void ECDsa_Verify ()
		{
			using (var ecdsa = ECDsa.Create (P256 (RfcX, RfcY, null))) {
				var signature = Hex (RfcSignature);
				Assert.IsTrue (ecdsa.VerifyData (sample, signature, HashAlgorithmName.SHA256), "right");
				Assert.IsFalse (ecdsa.VerifyData (sample, signature, HashAlgorithmName.SHA1), "other hash");
				Assert.IsFalse (ecdsa.VerifyData (new byte [6], signature, HashAlgorithmName.SHA256), "other data");
				Assert.IsFalse (ecdsa.VerifyData (sample, new byte [64], HashAlgorithmName.SHA256), "zero");
				Assert.IsFalse (ecdsa.VerifyData (sample, signature.Take (63).ToArray (), HashAlgorithmName.SHA256), "short");
				for (int i = 0; i < signature.Length; i += 9) {
					var wrong = (byte[])signature.Clone ();
					wrong [i] ^= 1;
					Assert.IsFalse (ecdsa.VerifyData (sample, wrong, HashAlgorithmName.SHA256), "byte " + i);
				}
				Assert.Throws<CryptographicException> (() => ecdsa.SignData (sample, HashAlgorithmName.SHA256), "no private key");
			}
		}

		[Test]
		public void ECDsa_Sign ()
		{
			using (var ecdsa = ECDsa.Create (P256 (RfcX, RfcY, RfcD)))
			using (var other = ECDsa.Create (P256 (RfcX, RfcY, null))) {
				var signature = ecdsa.SignData (sample, HashAlgorithmName.SHA256);
				Assert.AreEqual (64, signature.Length, "Length");
				Assert.IsTrue (other.VerifyData (sample, signature, HashAlgorithmName.SHA256), "VerifyData");
				Assert.AreEqual (RfcD, Hex (ecdsa.ExportParameters (true).D), "D");
			}
		}

		[Test]
		public void ECDsa_PointNotOnCurve ()
		{
			Assert.Throws<PlatformNotSupportedException> (() => ECDsa.Create (P256 (RfcX, RfcX, null)));
		}

		// NIST CAVS 14.1, ECC CDH primitive, P-256, count 0
		[Test]
		public void ECDiffieHellman_Derive ()
		{
			using (var alice = new ECDiffieHellmanCng ())
			using (var bob = new ECDiffieHellmanCng ()) {
				alice.ImportParameters (P256 ("ead218590119e8876b29146ff89ca61770c4edbbf97d38ce385ed281d8a6b230",
							      "28af61281fd35e2fa7002523acc85a429cb06ee6648325389f59edfce1405141",
							      "7d7dc5f71eb29ddaf80d6214632eeae03d9058af1fb6d22ed80badb62bc1a534"));
				bob.ImportParameters (P256 ("700c48f77f56584c5cc632ca65640db91b6bacce3a4df6b42ce7cc838833d287",
							    "db71e509e3fd9b060ddb20ba5c51dcc5948d46fbf640dfe0441782cab85fa4ac", null));
				var secret = Hex ("46fc62106420ff012e54a434fbdd2d25ccc5852060561e68040dd7778997bd7b");
				using (var sha256 = SHA256.Create ())
					Assert.AreEqual (Hex (sha256.ComputeHash (secret)), Hex (alice.DeriveKeyMaterial (bob.PublicKey)));
			}
		}

		// NIST SP 800-38A
		[Test]
		public void AesCng_KnownAnswers ()
		{
			const string plain = "6bc1bee22e409f96e93d7e117393172a";
			CheckAes ("2b7e151628aed2a6abf7158809cf4f3c", CipherMode.CBC, plain, "7649abac8119b246cee98e9b12e9197d");
			CheckAes ("2b7e151628aed2a6abf7158809cf4f3c", CipherMode.ECB, plain, "3ad77bb40d7a3660a89ecaf32466ef97");
			CheckAes ("603deb1015ca71be2b73aef0857d77811f352c073b6108d72d9810a30914dff4", CipherMode.CBC, plain, "f58c4c04d6e5f1ba779eabfb5f7bfbd6");
			CheckAes ("603deb1015ca71be2b73aef0857d77811f352c073b6108d72d9810a30914dff4", CipherMode.ECB, plain, "f3eed1bdb5d2a03c064b5a7e3db181f8");
		}

		static void CheckAes (string key, CipherMode mode, string plain, string expected)
		{
			using (var aes = new AesCng { Key = Hex (key), IV = Hex ("000102030405060708090a0b0c0d0e0f"), Mode = mode, Padding = PaddingMode.None }) {
				var encrypted = aes.CreateEncryptor ().TransformFinalBlock (Hex (plain), 0, 16);
				Assert.AreEqual (expected, Hex (encrypted), "encrypt " + mode);
				Assert.AreEqual (plain, Hex (aes.CreateDecryptor ().TransformFinalBlock (encrypted, 0, 16)), "decrypt " + mode);
			}
		}

		[Test]
		public void AesCng_WrongPadding ()
		{
			// The padding of these two blocks is 0x00.
			using (var aes = new AesCng { Padding = PaddingMode.None }) {
				var encrypted = aes.CreateEncryptor ().TransformFinalBlock (new byte [32], 0, 32);
				aes.Padding = PaddingMode.PKCS7;
				Assert.Throws<CryptographicException> (() => aes.CreateDecryptor ().TransformFinalBlock (encrypted, 0, 32));
			}
		}

		[Test]
		public void RSACng_Signature ()
		{
			using (var rsa = new RSACng (2048))
			using (var other = new RSACryptoServiceProvider ()) {
				var signature = rsa.SignData (sample, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
				other.PersistKeyInCsp = false;
				other.ImportParameters (rsa.ExportParameters (false));
				Assert.IsTrue (other.VerifyData (sample, "SHA256", signature), "RSACryptoServiceProvider");
				Assert.IsTrue (rsa.VerifyData (sample, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1), "right");
				Assert.IsFalse (rsa.VerifyData (sample, signature, HashAlgorithmName.SHA1, RSASignaturePadding.Pkcs1), "other hash");
				signature [20] ^= 1;
				Assert.IsFalse (rsa.VerifyData (sample, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1), "wrong");
			}
		}

		// EC P-256 key and its certificate, made with OpenSSL only for this test
		const string EcPfx =
			"MIIEMQIBAzCCA+cGCSqGSIb3DQEHAaCCA9gEggPUMIID0DCCAnIGCSqGSIb3DQEHBqCCAmMwggJfAgEAMIICWAYJKoZIhvcNAQcB" +
			"MFcGCSqGSIb3DQEFDTBKMCkGCSqGSIb3DQEFDDAcBAjHRgBBrnJrigICCAAwDAYIKoZIhvcNAgkFADAdBglghkgBZQMEASoEEK3h" +
			"O7Y6ixBGBCJ7HupuzuuAggHwdVEoWDRBIxeDIM4NrdnVUzq1jw5RS1O9m+l2KUCesYSpZI4bEf8SUG8Ux5kQZgji1xbZ0Tg2PbAX" +
			"welaGfs5TGqJzZ/ChBG7v6eNWgFDpSsGkjpP6K6nghtvcA7QmK4ExaG8ISQjqq7YWenjP0fhhmH6yBawsvvc60WCPURQ8EWB48jO" +
			"2SI5ACCt5hD5O9hjjwlJ41vLY8ebvAlA8FX5brW8AOUtRjeF/v614htDMrvM3GurWS7mic4dZUp2XJelWypwvgELfxB1YlLSq4fY" +
			"91Sp0pLWrwvVftYkJ0+pM/wQsYzhOc5CYCuuFGviSn97aAW3gvGIzDaiJUKiPMxxe9o7EMBCHU/htaUhSuodgOHnNlTZ5ajU9602" +
			"RRflEu81K6xLlzzrFoHe506jVLbdewPFoqbUI8IhattVjFPo7zLEshRW7BpuhA3gYk3o10kgYyQBF+YoJVP3Gw5svWM1YV0gDPNl" +
			"062i6nJmvEwSXYAfDOZwy2cbV+9VqeCXGr5uR6JNMVR9IIUPqmuPgITh1lEtk5U2bG/MNumKZJCdukYEQYRGJQjLyJh1Nsynfck5" +
			"sHDQAKrrHmBQGlR1qM5o2sgBddT4EijEiXLrN0NRNlwP3UITVROcuaVQGV2pIpGMdde3rWTIc/RTocoa7HMz4jCCAVYGCSqGSIb3" +
			"DQEHAaCCAUcEggFDMIIBPzCCATsGCyqGSIb3DQEMCgECoIHvMIHsMFcGCSqGSIb3DQEFDTBKMCkGCSqGSIb3DQEFDDAcBAjPnMSI" +
			"iF56/gICCAAwDAYIKoZIhvcNAgkFADAdBglghkgBZQMEASoEENmfWCku9QsY9SphyvjEYwsEgZBKNdCeG0gXh/Yy90kr/4WMN5D8" +
			"USkKeYVm+86SIDIhua1in9teTaQW3UXPvQTTp6y5icXOSVG1ZscS29N+bgnWY4ux2OJzx8P2DhYPHj1SQHgbnjicf4umJOFeHmFp" +
			"hF7ENki20v0Sygg8JHiFH9Kv0sJ9JqkJWek2eL8WIJ+0Ifu7R4Z/dO1m2uNBIa35OKAxOjATBgkqhkiG9w0BCRQxBh4EAGUAYzAj" +
			"BgkqhkiG9w0BCRUxFgQUuAd4cFb/6P9PQ7GSKvE0Kjs1VtQwQTAxMA0GCWCGSAFlAwQCAQUABCDJep3xZ3zUAJGgViL1CbMfaW0U" +
			"tdH+60ZDAXwf0KbqBAQIgm1SFDAZy+kCAggA";

		[Test]
		public void RSACng_SignatureFormatter ()
		{
			using (var rsa = new RSACng (1024))
			using (var other = new RSACryptoServiceProvider ())
			using (var sha256 = SHA256.Create ()) {
				var hash = sha256.ComputeHash (new byte [] { 1, 2, 3 });
				var formatter = new RSAPKCS1SignatureFormatter (rsa);
				formatter.SetHashAlgorithm ("SHA256");
				var signature = formatter.CreateSignature (hash);
				other.ImportParameters (rsa.ExportParameters (false));
				Assert.IsTrue (other.VerifyHash (hash, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1), "other class");

				var deformatter = new RSAPKCS1SignatureDeformatter (rsa);
				deformatter.SetHashAlgorithm ("SHA256");
				Assert.IsTrue (deformatter.VerifySignature (hash, signature), "valid");
				signature [5] ^= 1;
				Assert.IsFalse (deformatter.VerifySignature (hash, signature), "damaged signature");
				signature [5] ^= 1;
				hash [0] ^= 1;
				Assert.IsFalse (deformatter.VerifySignature (hash, signature), "other hash");
			}
		}

		[Test]
		public void Certificate_ECDsaKey ()
		{
			var cert = new X509Certificate2 (Convert.FromBase64String (EcPfx), "mot", X509KeyStorageFlags.Exportable);
			using (var key = cert.GetECDsaPrivateKey ())
			using (var publicKey = cert.GetECDsaPublicKey ())
			using (var otherKey = new ECDsaCng (256)) {
				var signature = key.SignData (sample, HashAlgorithmName.SHA256);
				Assert.IsTrue (publicKey.VerifyData (sample, signature, HashAlgorithmName.SHA256), "right");
				Assert.IsFalse (publicKey.VerifyData (new byte [6], signature, HashAlgorithmName.SHA256), "other data");
				Assert.IsNull (cert.GetRSAPrivateKey (), "RSA");

				var publicOnly = new X509Certificate2 (cert.RawData);
				Assert.IsNull (publicOnly.GetECDsaPrivateKey (), "no private key");
				Assert.IsTrue (publicOnly.CopyWithPrivateKey (key).HasPrivateKey, "CopyWithPrivateKey");
				Assert.Throws<ArgumentException> (() => publicOnly.CopyWithPrivateKey (otherKey), "other key");
			}
		}

		[Test]
		public void CngKey_Named ()
		{
			string name = "CngTest-" + Guid.NewGuid ();
			Assert.IsFalse (CngKey.Exists (name), "before");
			using (var key = CngKey.Create (CngAlgorithm.ECDsaP256, name)) {
				Assert.AreEqual (name, key.KeyName, "KeyName");
				Assert.IsTrue (CngKey.Exists (name), "created");
				Assert.Throws<CryptographicException> (() => CngKey.Create (CngAlgorithm.ECDsaP256, name), "twice");
				key.Delete ();
			}
			Assert.IsFalse (CngKey.Exists (name), "deleted");
		}
	}
}
