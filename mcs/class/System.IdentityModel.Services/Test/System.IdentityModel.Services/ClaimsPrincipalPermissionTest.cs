using System;
using System.IdentityModel.Services;
using NUnit.Framework;

namespace MonoTests.System.IdentityModel.Services
{
	[TestFixture]
	public class ClaimsPrincipalPermissionTest
	{
		[Test]
		public void Union_Intersect ()
		{
			var a = new ClaimsPrincipalPermission ("r", "a");
			var both = a.Union (new ClaimsPrincipalPermission ("s", "b"));
			Assert.IsTrue (a.IsSubsetOf (both), "#1");
			Assert.IsFalse (both.IsSubsetOf (a), "#2");
			Assert.IsTrue (both.Intersect (a).IsSubsetOf (a), "#3");
			Assert.IsTrue (a.IsUnrestricted (), "#4");
			Assert.IsNull (a.Union (null), "#5");
		}

		[Test]
		public void FromXml_Adds ()
		{
			var xml = new ClaimsPrincipalPermission ("r", "a").ToXml ();
			var read = new ClaimsPrincipalPermission ("s", "b");
			read.FromXml (xml);
			Assert.AreEqual (2, read.ToXml ().Children.Count, "#1");
			Assert.IsTrue (new ClaimsPrincipalPermission ("r", "a").IsSubsetOf (read), "#2");
		}

		[Test]
		public void Constructor_Null ()
		{
			Assert.Throws<ArgumentException> (() => new ClaimsPrincipalPermission (null, "a"), "#1");
			Assert.Throws<ArgumentNullException> (() => new ClaimsPrincipalPermission ("r", null), "#2");
		}

		[Test]
		public void Demand_NoConfiguration ()
		{
			Assert.Throws<InvalidOperationException> (() => new ClaimsPrincipalPermission ("resource", "action").Demand (), "#1");
			Assert.Throws<InvalidOperationException> (() => ClaimsPrincipalPermission.CheckAccess ("resource", "action"), "#2");
		}
	}
}
