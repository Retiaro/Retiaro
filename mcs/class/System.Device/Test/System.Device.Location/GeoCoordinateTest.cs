using System;
using System.Device.Location;
using System.Threading;

using NUnit.Framework;

namespace MonoTests.System.Device.Location
{
	[TestFixture]
	public class GeoCoordinateTest
	{
		[Test]
		public void Values ()
		{
			var c = new GeoCoordinate (50.85, 4.35, 13, 5, 10, 1.5, 270);
			Assert.AreEqual ("50.85, 4.35", c.ToString (), "#1");
			Assert.AreEqual (13, c.Altitude, "#2");
			Assert.AreEqual (5, c.HorizontalAccuracy, "#3");
			Assert.AreEqual (10, c.VerticalAccuracy, "#4");
			Assert.AreEqual (1.5, c.Speed, "#5");
			Assert.AreEqual (270, c.Course, "#6");
			Assert.IsTrue (c == new GeoCoordinate (50.85, 4.35), "#7");
			Assert.IsTrue (Double.IsNaN (new GeoCoordinate (1, 2, 3, 0, 0, 0, 0).HorizontalAccuracy), "#8");
			Assert.AreEqual ("Unknown", GeoCoordinate.Unknown.ToString (), "#9");
		}

		[Test]
		public void Distance ()
		{
			var brussels = new GeoCoordinate (50.85, 4.35);
			var paris = new GeoCoordinate (48.8567, 2.3508);
			Assert.AreEqual (263977, brussels.GetDistanceTo (paris), 1000, "#1");
			Assert.AreEqual (0, paris.GetDistanceTo (paris), "#2");
			Assert.Throws<ArgumentException> (() => paris.GetDistanceTo (GeoCoordinate.Unknown), "#3");
		}

		[Test]
		public void Limits ()
		{
			Assert.AreEqual ("Latitude", Assert.Throws<ArgumentOutOfRangeException> (() => new GeoCoordinate (90.1, 0)).ParamName, "#1");
			Assert.AreEqual ("Longitude", Assert.Throws<ArgumentOutOfRangeException> (() => new GeoCoordinate (0, -180.1)).ParamName, "#2");
			Assert.AreEqual ("course", Assert.Throws<ArgumentOutOfRangeException> (() => new GeoCoordinate { Course = 361 }).ParamName, "#3");
			Assert.AreEqual ("speed", Assert.Throws<ArgumentOutOfRangeException> (() => new GeoCoordinate { Speed = -1 }).ParamName, "#4");
		}

		[Test]
		public void Address ()
		{
			var address = new CivicAddress (null, null, null, "Brussels", "BE", null, "1000", null);
			Assert.IsFalse (address.IsUnknown, "#1");
			Assert.AreEqual ("Brussels", address.City, "#2");
			Assert.AreEqual (String.Empty, address.Building, "#3");
			Assert.IsTrue (CivicAddress.Unknown.IsUnknown, "#4");
			Assert.Throws<ArgumentException> (() => new CivicAddress (null, "", null, null, null, null, null, null), "#5");
		}

		[Test]
		public void Resolver ()
		{
			var resolver = new CivicAddressResolver ();
			Assert.IsTrue (resolver.ResolveAddress (new GeoCoordinate (1, 2)).IsUnknown, "#1");
			Assert.Throws<ArgumentException> (() => resolver.ResolveAddress (GeoCoordinate.Unknown), "#2");

			using (var done = new ManualResetEvent (false)) {
				CivicAddress address = null;
				resolver.ResolveAddressCompleted += (o, e) => { address = e.Address; done.Set (); };
				resolver.ResolveAddressAsync (new GeoCoordinate (1, 2));
				Assert.IsTrue (done.WaitOne (10000), "#3");
				Assert.IsTrue (address.IsUnknown, "#4");
			}
		}
	}
}
