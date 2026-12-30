//
// KeyContainerPermissionTest.cs - NUnit Test Cases for KeyContainerPermission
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
using System.Security.Permissions;

using NUnit.Framework;

namespace MonoTests.System.Security.Permissions {

	[TestFixture]
	public class KeyContainerPermissionTest {

		[Test]
		public void Flags ()
		{
			foreach (var flags in new[] { KeyContainerPermissionFlags.NoFlags, KeyContainerPermissionFlags.Create, KeyContainerPermissionFlags.AllFlags }) {
				Assert.AreEqual (flags, new KeyContainerPermission (flags).Flags, "permission " + flags);
				Assert.AreEqual (flags, new KeyContainerPermissionAccessEntry ("name", flags).Flags, "entry " + flags);
			}
		}

		[Test]
		public void Flags_Invalid ()
		{
			var flags = (KeyContainerPermissionFlags)0x40000000;
			Assert.Throws<ArgumentException> (() => new KeyContainerPermission (flags), "permission");
			Assert.Throws<ArgumentException> (() => new KeyContainerPermissionAccessEntry ("name", flags), "entry");
		}

		[Test]
		public void AccessEntries ()
		{
			var permission = new KeyContainerPermission (KeyContainerPermissionFlags.NoFlags);
			Assert.AreEqual (0, permission.AccessEntries.Count, "empty");
			permission.AccessEntries.Add (new KeyContainerPermissionAccessEntry ("name", KeyContainerPermissionFlags.Open));
			Assert.AreEqual (1, permission.AccessEntries.Count, "added");
			Assert.AreEqual ("name", ((KeyContainerPermission)permission.Copy ()).AccessEntries [0].KeyContainerName, "copy");
		}
	}
}
