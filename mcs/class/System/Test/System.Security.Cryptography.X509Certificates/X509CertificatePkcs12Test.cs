//
// X509CertificatePkcs12Test.cs - PKCS#12 files that current tools write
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

using NUnit.Framework;

namespace MonoTests.System.Security.Cryptography.X509Certificates {

	[TestFixture]
	public class X509CertificatePkcs12Test {

		const string Password = "mot";

		// These files come from "openssl pkcs12 -export" (OpenSSL 3), with keys made only for these tests.

		// RSA key, its certificate and the one of its CA: AES-256-CBC, PBKDF2 with HMAC-SHA256, SHA-256 MAC
		const string RsaChain =
			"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" +
			"DWoECI92Uf6A5LX1AgIIAA==";

		// EC P-256 key and its certificate: the same algorithms
		const string Ec =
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

		// the same with a SHA-512 MAC
		const string EcSha512 =
			"MIIELAIBAzCCA8IGCSqGSIb3DQEHAaCCA7MEggOvMIIDqzCCAmIGCSqGSIb3DQEHBqCCAlMwggJPAgEAMIICSAYJKoZIhvcNAQcB" +
			"MFcGCSqGSIb3DQEFDTBKMCkGCSqGSIb3DQEFDDAcBAgv6W9jevHS/AICCAAwDAYIKoZIhvcNAgkFADAdBglghkgBZQMEASoEENx2" +
			"B2+ESYabUcIToGR7nWeAggHgGb5f9CLjIFkUHEpHb8kE0DJTdyfvI+m+CVvwqj8ZddSa2n8U31BNyAFQZ9mYpa1IjiNtCG/9sPiD" +
			"CYBRNO0ZljV+NZkt74Z5FYxugtAPFRDgJ0yzr7GkR3/Ew2lwJLOQy1cQRvCUiH3jElJinPdGLjdfM7kRbEy3S8onjHzvLR4b7X1I" +
			"SAJozk37mvis1l/nPWP6wxJnYLK5zJnZhzGXNAziRbyCD46klDwbq1hLt56rFKDWU0njShtoOuvW3sKAGqxKVe+JBiGvzld8Y+Y1" +
			"cCz/u+z3JyR2bruJAG4P7PnUWunid8wOsh9fP3U4LEHFoygp7zaDvBKPqBI14zsrDLA85t5xB6vNJHmzKX7Aweb2MPMXF/PwrCfw" +
			"PdwTO0FSb8/OMjP3k0+TQu3hV307Es+G2nlAOmyLOuUTF/RDM47qqkswjylTdZQRk9OMnmujPkw71TvB+DI5V4d+O5gMRlIxy4sg" +
			"O58BnIM2loslT9TZmgzpaRfGhzOqwKeFNroCqrFktLl5Vwg3TGqpDKQCOLl0ZXAuxNzyAawrsjImh4dAbcO3hztqQrk5lLxrGI2N" +
			"4SKvg2Fd/y4DNDeyNJjFjDZsiaxOsfmKlWoaaOxiKML9MqFquUp0oRZoj+x2ZouKMIIBQQYJKoZIhvcNAQcBoIIBMgSCAS4wggEq" +
			"MIIBJgYLKoZIhvcNAQwKAQKgge8wgewwVwYJKoZIhvcNAQUNMEowKQYJKoZIhvcNAQUMMBwECNtxw486XeZAAgIIADAMBggqhkiG" +
			"9w0CCQUAMB0GCWCGSAFlAwQBKgQQaBf0Cu+7RNEcaSa5KD6R1QSBkMibmmYbBjl+5eWsr9/5IAy7DdOTqTvaNHcrydKfdbK9WJpH" +
			"Ab1GI4fHQDJthhXAeWMBaezF4kdfwlfVVy0kDIykG7qgEfK2iRnds43ygit1oRvYU85JbIiDFvQ3jXi6ho5Y26MTlLP3Ww377bFB" +
			"IOeppykZ4xgFjE0v0qw1fr3+p2mRj+q/reGr4RyA6V9x+jElMCMGCSqGSIb3DQEJFTEWBBS4B3hwVv/o/09DsZIq8TQqOzVW1DBh" +
			"MFEwDQYJYIZIAWUDBAIDBQAEQMRhJ4vHJaAQJBG8Yw9TFk7YjF2+X6PWKhxj0YuuDSaznIXxr36W75zGbK4QlmPc9eh2z9dSczJD" +
			"BaOjGdnn3wIECDOraLysNAReAgIIAA==";

		// the same without a MAC
		const string EcNoMac =
			"MIIDVAIBAzCCA00GCSqGSIb3DQEHAaCCAz4EggM6MIIDNjCCAe0GCSqGSIb3DQEHAaCCAd4EggHaMIIB1jCCAdIGCyqGSIb3DQEM" +
			"CgEDoIIBmjCCAZYGCiqGSIb3DQEJFgGgggGGBIIBgjCCAX4wggEloAMCAQICFGB9hMpCQTVXvfg3jOGo7bFCjxivMAoGCCqGSM49" +
			"BAMCMBUxEzARBgNVBAMMCmVjMjU2LnRlc3QwHhcNMjYxMjMwMTQ1MTEzWhcNMzYxMjI3MTQ1MTEzWjAVMRMwEQYDVQQDDAplYzI1" +
			"Ni50ZXN0MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAERObtMgAhgp9VDpH8vJ5NU8qhyP3itO/I5smj8cbOT8JAioULphq1h/A1" +
			"hd7N3HMT9mKlzlSnvVTW/N6dbmexwKNTMFEwHQYDVR0OBBYEFCPfDIW0xM0OncYPz0EIfkrGms2nMB8GA1UdIwQYMBaAFCPfDIW0" +
			"xM0OncYPz0EIfkrGms2nMA8GA1UdEwEB/wQFMAMBAf8wCgYIKoZIzj0EAwIDRwAwRAIgAcLOdENXEJ8/LOKmGDjm3a7ZRtD4gOnj" +
			"znOFFIXqDjsCIFFLvThaXujJ99EkKlIV6bId17GqcbYFWb7RnQQDIXgxMSUwIwYJKoZIhvcNAQkVMRYEFLgHeHBW/+j/T0Oxkirx" +
			"NCo7NVbUMIIBQQYJKoZIhvcNAQcBoIIBMgSCAS4wggEqMIIBJgYLKoZIhvcNAQwKAQKgge8wgewwVwYJKoZIhvcNAQUNMEowKQYJ" +
			"KoZIhvcNAQUMMBwECIVnRDxFpb4QAgIIADAMBggqhkiG9w0CCQUAMB0GCWCGSAFlAwQBKgQQDueSmnmclrXmGBlLZgbwzQSBkM6k" +
			"xforhhdceAz9ZpBG0H8m9yyzUDsAGMJyUhquG4q2/fm5af6zYinkgjMycpB12msyOoykZzhpzh5OBiyGlws3ynyNPBwsBm7ALfmV" +
			"ORn8QRgC0RCY1t8hU5XF9Zzd5i1KJOqOtr34C3fAjWxQGnO9r4Ft6TIsCTwlFObJw8AGVb2WYtYIDpQAjsFnyujQVzElMCMGCSqG" +
			"SIb3DQEJFTEWBBS4B3hwVv/o/09DsZIq8TQqOzVW1A==";

		// the same with an empty password
		const string EcEmptyPassword =
			"MIIEDAIBAzCCA8IGCSqGSIb3DQEHAaCCA7MEggOvMIIDqzCCAmIGCSqGSIb3DQEHBqCCAlMwggJPAgEAMIICSAYJKoZIhvcNAQcB" +
			"MFcGCSqGSIb3DQEFDTBKMCkGCSqGSIb3DQEFDDAcBAikaY1OKl6bkgICCAAwDAYIKoZIhvcNAgkFADAdBglghkgBZQMEASoEEG4a" +
			"UkxOdSGR6a8vcdP9WWWAggHgq0ak+FHEsdLVodK/OWuaVqKEVx4qT91prYFb6A3T5/P2WAglnPbOuqmv8+RbBV2FvTP0l3kHR2QZ" +
			"BacgKmHS4f9nEiAzPUTW8KpbP/yjhNQrCAzmR36LwY0xc2QnyQZ6LV+tzEKQR+AkHTiMKc6Ory0X4yyYPSbOl5wzUuPedMqbt3RQ" +
			"V+n308ejN9kS4OrkOCTGOPCBsVw+jA14xMXbRkStZKveas6VVi/m7M6XOR5XqLaCXBr5QqKJqcdca8ZJDC33uWA3u4EFMzrZCVW3" +
			"sp5X4OoAN2kqE3G3a6zjxaooqm4NpwFsqFWhcDglemL+VCS9SZtgRKZKYvv1kkQudjAs5w0xCqNx7FN1d0OV8uzU83YHdVW0U17U" +
			"zOwtYXElmEx4jSNw2kz+/1u6RH9+XIXz7KcbNEDcsLsrCLLq5auWn4byKyQc+OecqOqTM4BB+t8pUJZ7+ADqvtHDXbH6CtMzf7F/" +
			"H/OkpG2PwFR6y5RH/ILo1RdDIfzcHE2OeDMMOPglDxhETGXWWG1SW+N6AIqaDl3usIdqAJ18IyZ9P1rFkYRhHUHG39YL02A1QeE3" +
			"m1bVJhPijkuFN0vAtdGUDn+YguvParOPnGk2bbKaODMtyKu1wf4Cv9o0fF9Gti3ZMIIBQQYJKoZIhvcNAQcBoIIBMgSCAS4wggEq" +
			"MIIBJgYLKoZIhvcNAQwKAQKgge8wgewwVwYJKoZIhvcNAQUNMEowKQYJKoZIhvcNAQUMMBwECHAWl+Mxu3MuAgIIADAMBggqhkiG" +
			"9w0CCQUAMB0GCWCGSAFlAwQBKgQQlMeOQ8k20WUiBYFvz8QojASBkJ8vycKAQUNnQbXzWIZ74GnfkWi8OdB9Dg6POCaeQ99dyCO2" +
			"yrL3ptOkMrBcvPpl0w+geNppH3rkAJHHT/5VwjQxkuk1LN7AP26j8UDYqDj+iglxk7FaGL7ULqJ2IXLbr9j0ykCLkie7DQX4L8yd" +
			"fQrEkknp6m6xxGng7LXZcn8pm0v9twJ/GvDSbiQ8AMqa6DElMCMGCSqGSIb3DQEJFTEWBBS4B3hwVv/o/09DsZIq8TQqOzVW1DBB" +
			"MDEwDQYJYIZIAWUDBAIBBQAEIHvJoJlBnIzA95Nc9nw4R5kJPVbeV3MKvd/8CvRy1OqhBAiI9kjlAN6NzAICCAA=";

		// only the certificate
		const string CertificateOnly =
			"MIICpwIBAzCCAl0GCSqGSIb3DQEHAaCCAk4EggJKMIICRjCCAkIGCSqGSIb3DQEHBqCCAjMwggIvAgEAMIICKAYJKoZIhvcNAQcB" +
			"MFcGCSqGSIb3DQEFDTBKMCkGCSqGSIb3DQEFDDAcBAgeeIkwjhyA/gICCAAwDAYIKoZIhvcNAgkFADAdBglghkgBZQMEASoEEEvn" +
			"csuk0b+uq8Tz1HpTSziAggHAuSJ5Ld9dJ2MfBoRBYzGGMqy4cCoGRT5Ps+8jDsSzg2aHlelgsdErnf9bXvDlnbLFFQg9uxxTA8kW" +
			"X13xzRj9nha/sMaWBE2aPG8rJvgeNNBmgM+c28O+NZ+irJUmeIvM+NgdguKlz2AduRU/KIz1rw/B5kso4ZH8eyqQhmWPxLHey0md" +
			"ck+ZCgauc6LgGGNMC21X/O237RW5tWd6FMJUpnE3BVFwDIwZg22W8Jr1L1h+FoWPZkdEWJgPozbRVQJ0Y5c+zHhsFraUkYq32Jr0" +
			"kFnVdpJtWRrK4vbXYb8hQATMx+ldUt/zb/D6bpRiQpa/qPcbUeTcp/g2egWLbx8+lC5rknfKCqHsvI9+JSpNZfuHqTDQ+xKMz8ia" +
			"6zgKAJrBC6soBYpfTonkV9f95QrpAmQrx81lw667I0G1k5VgU5KgUqq1Ar5b4/WLLewCP+VT3zFlSxRDN63RsSESugYAYLLLbJXB" +
			"VUzeqbH2InnwLNTVOalwgdGaWSkF1qHdSOBoFTCm4YIaiHetzY0S2mxJTTGWMB+6uv2LaIn3L3n/GvEI6ig1eYEGyrDHYoHgMi3z" +
			"KoAPx8fwwF2ZJgSgvil3njBBMDEwDQYJYIZIAWUDBAIBBQAEIJgf6n4W2DFnGH/n+oHDQ0TImcIneMfksBj9qJy/9a3GBAj2srS5" +
			"jU8VCwICCAA=";

		static X509Certificate2 Load (string data, string password)
		{
			return new X509Certificate2 (Convert.FromBase64String (data), password, X509KeyStorageFlags.Exportable);
		}

		[Test]
		public void RsaKey ()
		{
			var cert = Load (RsaChain, Password);
			Assert.AreEqual ("retiaro.test", cert.GetNameInfo (X509NameType.SimpleName, false), "name");
			Assert.IsTrue (cert.HasPrivateKey, "HasPrivateKey");

			GC.Collect ();
			GC.WaitForPendingFinalizers ();

			var data = new byte[] { 1, 2, 3 };
			var signature = ((RSACryptoServiceProvider)cert.PrivateKey).SignData (data, "SHA1");
			var publicKey = (RSACryptoServiceProvider)cert.PublicKey.Key;
			Assert.IsTrue (publicKey.VerifyData (data, "SHA1", signature), "right signature");
			signature [5] ^= 1;
			Assert.IsFalse (publicKey.VerifyData (data, "SHA1", signature), "wrong signature");
		}

		[Test]
		public void EcKey ()
		{
			foreach (var data in new[] { Ec, EcSha512, EcNoMac }) {
				var cert = Load (data, Password);
				Assert.AreEqual ("CN=ec256.test", cert.Subject, "Subject");
				Assert.IsTrue (cert.HasPrivateKey, "HasPrivateKey");
			}
		}

		static bool HasStatus (X509Certificate2 certificate, X509ChainStatusFlags status)
		{
			var chain = new X509Chain ();
			chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
			Assert.IsFalse (chain.Build (certificate), "untrusted");
			foreach (var s in chain.ChainStatus)
				if ((s.Status & status) != 0)
					return true;
			return false;
		}

		[Test]
		public void EcKey_Chain ()
		{
			var certificate = new X509Certificate2 (Convert.FromBase64String (Ec), Password);
			Assert.AreEqual (certificate.Subject, certificate.Issuer, "self-signed");
			Assert.IsTrue (HasStatus (certificate, X509ChainStatusFlags.UntrustedRoot), "UntrustedRoot");
			Assert.IsFalse (HasStatus (certificate, X509ChainStatusFlags.NotSignatureValid), "valid signature");

			var data = certificate.RawData;
			data [data.Length - 1] ^= 1;
			Assert.IsTrue (HasStatus (new X509Certificate2 (data), X509ChainStatusFlags.NotSignatureValid), "damaged signature");
		}

		[Test]
		[Category ("NotDotNet")] // which exports the key too
		public void EcKey_Export ()
		{
			var certificate = new X509Certificate2 (Convert.FromBase64String (Ec), Password, X509KeyStorageFlags.Exportable);
			Assert.Throws<PlatformNotSupportedException> (() => certificate.Export (X509ContentType.Pfx, Password));
		}

		[Test]
		[Category ("NotDotNet")] // which takes the certificate without a usable key
		public void WrongPassword_NoMac ()
		{
			Assert.Throws<CryptographicException> (() => new X509Certificate2 (Convert.FromBase64String (EcNoMac), Password + "x"));
		}

		[Test]
		public void WrongPassword ()
		{
			foreach (var data in new[] { RsaChain, Ec, EcSha512, EcEmptyPassword, CertificateOnly }) {
				Assert.Throws<CryptographicException> (() => Load (data, "MOT"), "wrong");
				if (data != EcEmptyPassword) {
					Assert.Throws<CryptographicException> (() => Load (data, ""), "empty");
					Assert.Throws<CryptographicException> (() => Load (data, null), "null");
				}
			}
		}

		[Test]
		public void MissingPassword ()
		{
			var e = Assert.Throws<CryptographicException> (() => new X509Certificate2 (Convert.FromBase64String (RsaChain)));
			Assert.AreEqual (unchecked ((int)0x80131430), e.HResult, "HResult");
		}

		[Test]
		public void EmptyPassword ()
		{
			Assert.IsTrue (Load (EcEmptyPassword, "").HasPrivateKey, "empty");
			Assert.IsTrue (Load (EcEmptyPassword, null).HasPrivateKey, "null");
		}

		[Test]
		public void DamagedFile ()
		{
			var data = Convert.FromBase64String (Ec);
			for (int i = 0; i < data.Length; i += 37) {
				var damaged = (byte[])data.Clone ();
				damaged [i] ^= 0x10;
				Assert.Throws<CryptographicException> (() => new X509Certificate2 (damaged, Password), "byte " + i);
			}
			Assert.Throws<CryptographicException> (() => new X509Certificate2 (data.Take (data.Length - 1).ToArray (), Password), "cut");
		}

		[Test]
		public void WithoutKey ()
		{
			var cert = Load (CertificateOnly, Password);
			Assert.AreEqual ("CN=ec256.test", cert.Subject, "Subject");
			Assert.IsFalse (cert.HasPrivateKey, "HasPrivateKey");
			Assert.IsNull (cert.PrivateKey, "PrivateKey");
		}

		[Test]
		public void Collection ()
		{
			var collection = new X509Certificate2Collection ();
			collection.Import (Convert.FromBase64String (RsaChain), Password, X509KeyStorageFlags.DefaultKeySet);
			Assert.AreEqual (2, collection.Count, "Count");
			Assert.AreEqual ("CN=Retiaro Test CA", collection [0].Subject, "CA");
			Assert.IsFalse (collection [0].HasPrivateKey, "CA key");
			Assert.AreEqual ("retiaro.test", collection [1].GetNameInfo (X509NameType.SimpleName, false), "end entity");
			Assert.IsTrue (collection [1].HasPrivateKey, "end entity key");
		}

		[Test]
		public void ContentType ()
		{
			foreach (var data in new[] { RsaChain, EcNoMac, CertificateOnly })
				Assert.AreEqual (X509ContentType.Pfx, X509Certificate2.GetCertContentType (Convert.FromBase64String (data)));
		}
	}
}
