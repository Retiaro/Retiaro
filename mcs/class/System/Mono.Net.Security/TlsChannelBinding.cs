//
// TlsChannelBinding.cs: channel bindings of a TLS connection (RFC 5929)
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
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.
//

using System;
using System.Runtime.InteropServices;
using System.Security.Authentication.ExtendedProtection;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Mono.Net.Security
{
	static class TlsChannelBinding
	{
		// SEC_CHANNEL_BINDINGS: eight 32-bit fields, the last two are the length and the offset of the data.
		const int HeaderSize = 32;
		const int LengthOffset = 24;
		const int DataOffsetOffset = 28;

		public static ChannelBinding CreateEndpoint (X509Certificate certificate)
		{
			if (certificate == null)
				return null;

			var certificate2 = certificate as X509Certificate2 ?? new X509Certificate2 (certificate);
			using (HashAlgorithm hash = GetHash (certificate2.SignatureAlgorithm.Value))
				return Create ("tls-server-end-point:", hash.ComputeHash (certificate2.RawData));
		}

		public static ChannelBinding CreateUnique (byte[] finished)
		{
			return finished == null ? null : Create ("tls-unique:", finished);
		}

		// MD5 and SHA1 are replaced by SHA256.
		static HashAlgorithm GetHash (string signature)
		{
			switch (signature) {
			case "1.2.840.10045.4.3.3":
			case "1.2.840.113549.1.1.12":
				return SHA384.Create ();
			case "1.2.840.10045.4.3.4":
			case "1.2.840.113549.1.1.13":
				return SHA512.Create ();
			default:
				return SHA256.Create ();
			}
		}

		static ChannelBinding Create (string prefix, byte[] data)
		{
			byte[] name = Encoding.ASCII.GetBytes (prefix);
			var bindings = new byte [HeaderSize + name.Length + data.Length];
			BitConverter.GetBytes (name.Length + data.Length).CopyTo (bindings, LengthOffset);
			BitConverter.GetBytes (HeaderSize).CopyTo (bindings, DataOffsetOffset);
			name.CopyTo (bindings, HeaderSize);
			data.CopyTo (bindings, HeaderSize + name.Length);

			var result = SafeLocalFreeChannelBinding.LocalAlloc (bindings.Length);
			Marshal.Copy (bindings, 0, result.DangerousGetHandle (), bindings.Length);
			return result;
		}
	}
}
