using System;
using System.IdentityModel.Services;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;

namespace MonoTests.System.IdentityModel.Services
{
	[TestFixture]
	public class MachineKeyTransformTest
	{
		[Test]
		public void RoundTrip_Modified ()
		{
			var transform = new MachineKeyTransform ();
			var data = transform.Encode (Encoding.UTF8.GetBytes ("session"));
			Assert.AreEqual ("session", Encoding.UTF8.GetString (transform.Decode (data)), "#1");
			for (int i = 0; i < data.Length; i++) {
				var modified = (byte []) data.Clone ();
				modified [i] ^= 1;
				Assert.Throws<CryptographicException> (() => transform.Decode (modified), "#2-" + i);
			}
		}
	}
}
