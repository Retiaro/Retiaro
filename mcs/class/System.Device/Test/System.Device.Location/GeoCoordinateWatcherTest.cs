using System;
using System.Collections.Generic;
using System.Device.Location;
using System.Runtime.InteropServices;
using System.Threading;

using NUnit.Framework;

namespace MonoTests.System.Device.Location
{
	[TestFixture]
	public class GeoCoordinateWatcherTest
	{
		[SetUp]
		public void SetUp ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("The watcher needs COM.");
		}

		[Test]
		public void NotStarted ()
		{
			var watcher = new GeoCoordinateWatcher (GeoPositionAccuracy.High);
			Assert.AreEqual (GeoPositionAccuracy.High, watcher.DesiredAccuracy, "#1");
			Assert.AreEqual (GeoPositionStatus.NoData, watcher.Status, "#2");
			Assert.IsTrue (watcher.Position.Location.IsUnknown, "#3");
			Assert.IsFalse (watcher.TryStart (true, TimeSpan.Zero), "#4");
			Assert.Throws<ArgumentOutOfRangeException> (() => watcher.MovementThreshold = -1, "#5");
			watcher.Dispose ();
			Assert.Throws<ObjectDisposedException> (() => watcher.Start (), "#6");
		}

		[Test]
		public void Sensor ()
		{
			using (var sensor = new FakeSensor ())
			using (var moved = new AutoResetEvent (false)) {
				var watcher = new GeoCoordinateWatcher (GeoPositionAccuracy.High);
				var positions = new List<GeoPosition<GeoCoordinate>> ();
				watcher.PositionChanged += (o, e) => { positions.Add (e.Position); moved.Set (); };
				Assert.IsTrue (sensor.Registered.WaitOne (10000), "#1");
				Assert.AreEqual (1, sensor.Accuracy, "#2");
				Assert.IsTrue (watcher.TryStart (false, TimeSpan.FromSeconds (10)), "#3");
				Assert.IsTrue (moved.WaitOne (10000), "#4");

				Assert.AreEqual (GeoPositionStatus.Ready, watcher.Status, "#5");
				Assert.AreEqual (GeoPositionPermission.Granted, watcher.Permission, "#6");
				Assert.AreEqual (new DateTimeOffset (2020, 2, 3, 4, 5, 6, 7, TimeSpan.Zero), positions [0].Timestamp, "#7");
				GeoCoordinate location = positions [0].Location;
				Assert.AreEqual ("50.85, 4.35", location.ToString (), "#8");
				Assert.AreEqual (13, location.Altitude, "#9");
				Assert.AreEqual (5, location.HorizontalAccuracy, "#10");
				Assert.AreEqual (90, location.Course, "#11");
				Assert.AreEqual (10 * 463.0 / 900.0, location.Speed, "#12");
				Assert.AreEqual ("Brussels", new CivicAddressResolver ().ResolveAddress (location).City, "#13");

				watcher.MovementThreshold = 1000;
				sensor.Move (50.8501);
				Assert.IsFalse (moved.WaitOne (500), "#14");
				sensor.Move (51);
				Assert.IsTrue (moved.WaitOne (10000), "#15");
				Assert.AreEqual (51, positions [1].Location.Latitude, "#16");

				using (var changed = new AutoResetEvent (false)) {
					GeoPositionStatus status = GeoPositionStatus.Ready;
					watcher.StatusChanged += (o, e) => { status = e.Status; changed.Set (); };
					sensor.ChangeStatus (2);
					Assert.IsTrue (changed.WaitOne (10000), "#17");
					Assert.AreEqual (GeoPositionStatus.NoData, status, "#18");
					Assert.AreEqual (GeoPositionPermission.Denied, watcher.Permission, "#19");
				}

				watcher.Dispose ();
				Assert.IsTrue (sensor.Unregistered, "#20");
			}
		}

		class FakeSensor : IDisposable
		{
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int QueryInterface (IntPtr self, ref Guid iid, out IntPtr result);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int Count (IntPtr self);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int CreateInstance (IntPtr self, IntPtr outer, ref Guid iid, out IntPtr result);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int LockServer (IntPtr self, int locked);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int Register (IntPtr self, IntPtr events, ref Guid type, int interval);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int Unregister (IntPtr self, ref Guid type);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int GetReport (IntPtr self, ref Guid type, out IntPtr report);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int GetInt (IntPtr self, ref Guid type, ref int value);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int SetInt (IntPtr self, ref Guid type, int value);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int RequestPermissions (IntPtr self, IntPtr window, ref Guid types, int count, int modal);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int GetGuid (IntPtr self, out Guid value);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int GetTime (IntPtr self, IntPtr time);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int GetValue (IntPtr self, IntPtr key, IntPtr variant);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int GetDouble (IntPtr self, out double value);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int PositionChanged (IntPtr self, ref Guid type, IntPtr report);
			[UnmanagedFunctionPointer (CallingConvention.StdCall)] delegate int StatusChanged (IntPtr self, ref Guid type, int status);

			[DllImport ("ole32.dll")]
			static extern int CoRegisterClassObject (ref Guid clsid, IntPtr factory, int context, int flags, out int cookie);
			[DllImport ("ole32.dll")]
			static extern int CoRevokeClassObject (int cookie);

			const int E_NOINTERFACE = unchecked ((int) 0x80004002);

			static readonly Guid unknown = new Guid ("00000000-0000-0000-C000-000000000046");
			static readonly Guid classFactory = new Guid ("00000001-0000-0000-C000-000000000046");
			static readonly Guid clsid = new Guid ("E5B8E079-EE6D-4E33-A438-C87F2E959254");
			static readonly Guid location = new Guid ("AB2ECE69-56D9-4F28-B525-DE1B0EE44237");
			static readonly Guid report = new Guid ("C8B7F7EE-75D0-4DB9-B62D-7A0F369CA456");
			static readonly Guid latLong = new Guid ("7FED806D-0EF8-4F07-80AC-36A0BEAE3134");

			readonly List<Delegate> delegates = new List<Delegate> ();
			IntPtr locationObject, reportObject, events;
			double latitude = 50.85;
			int status = 4;
			int cookie;

			public readonly ManualResetEvent Registered = new ManualResetEvent (false);
			public int Accuracy;
			public bool Unregistered;

			public FakeSensor ()
			{
				reportObject = Create (new[] { report, latLong },
					new GetGuid ((IntPtr self, out Guid value) => { value = Guid.Empty; return 0; }),
					new GetTime (Time), new GetValue (Property),
					new GetDouble ((IntPtr self, out double value) => { value = latitude; return 0; }),
					new GetDouble ((IntPtr self, out double value) => { value = 4.35; return 0; }),
					new GetDouble ((IntPtr self, out double value) => { value = 5; return 0; }),
					new GetDouble ((IntPtr self, out double value) => { value = 13; return 0; }),
					new GetDouble ((IntPtr self, out double value) => { value = 10; return 0; }));
				locationObject = Create (new[] { location },
					new Register ((IntPtr self, IntPtr sink, ref Guid type, int interval) => {
						Marshal.AddRef (sink);
						events = sink;
						Registered.Set ();
						return 0;
					}),
					new Unregister ((IntPtr self, ref Guid type) => { Unregistered = true; return 0; }),
					new GetReport ((IntPtr self, ref Guid type, out IntPtr result) => { result = reportObject; return 0; }),
					new GetInt ((IntPtr self, ref Guid type, ref int value) => { value = status; return 0; }),
					new GetInt ((IntPtr self, ref Guid type, ref int value) => 0),
					new SetInt ((IntPtr self, ref Guid type, int value) => 0),
					new GetInt ((IntPtr self, ref Guid type, ref int value) => { value = Accuracy; return 0; }),
					new SetInt ((IntPtr self, ref Guid type, int value) => { Accuracy = value; return 0; }),
					new RequestPermissions ((IntPtr self, IntPtr window, ref Guid types, int count, int modal) => 0));
				IntPtr factory = Create (new[] { classFactory },
					new CreateInstance ((IntPtr self, IntPtr outer, ref Guid iid, out IntPtr result) => {
						result = iid == unknown || iid == location ? locationObject : IntPtr.Zero;
						return result == IntPtr.Zero ? E_NOINTERFACE : 0;
					}),
					new LockServer ((self, locked) => 0));

				OnPool (() => {
					Guid id = clsid;
					Marshal.ThrowExceptionForHR (CoRegisterClassObject (ref id, factory, 1, 1, out cookie));
				});
			}

			public void Move (double newLatitude)
			{
				latitude = newLatitude;
				OnPool (() => {
					Guid type = latLong;
					Method<PositionChanged> (events, 3) (events, ref type, reportObject);
				});
			}

			public void ChangeStatus (int newStatus)
			{
				status = newStatus;
				OnPool (() => {
					Guid type = latLong;
					Method<StatusChanged> (events, 4) (events, ref type, newStatus);
				});
			}

			public void Dispose ()
			{
				OnPool (() => CoRevokeClassObject (cookie));
			}

			static void OnPool (Action action)
			{
				Exception error = null;
				using (var done = new ManualResetEvent (false)) {
					ThreadPool.QueueUserWorkItem (o => {
						try {
							action ();
						} catch (Exception e) {
							error = e;
						}
						done.Set ();
					});
					done.WaitOne ();
				}
				if (error != null)
					throw error;
			}

			static T Method<T> (IntPtr obj, int slot)
			{
				return (T) (object) Marshal.GetDelegateForFunctionPointer (Marshal.ReadIntPtr (Marshal.ReadIntPtr (obj), slot * IntPtr.Size), typeof (T));
			}

			IntPtr Create (Guid[] interfaces, params Delegate[] methods)
			{
				IntPtr obj = Marshal.AllocCoTaskMem (IntPtr.Size);
				var all = new List<Delegate> {
					new QueryInterface ((IntPtr self, ref Guid iid, out IntPtr result) => {
						result = iid == unknown || Array.IndexOf (interfaces, iid) >= 0 ? obj : IntPtr.Zero;
						return result == IntPtr.Zero ? E_NOINTERFACE : 0;
					}),
					new Count (self => 2),
					new Count (self => 1)
				};
				all.AddRange (methods);
				IntPtr table = Marshal.AllocCoTaskMem (all.Count * IntPtr.Size);
				for (int i = 0; i < all.Count; i++)
					Marshal.WriteIntPtr (table, i * IntPtr.Size, Marshal.GetFunctionPointerForDelegate (all [i]));
				Marshal.WriteIntPtr (obj, table);
				delegates.AddRange (all);
				return obj;
			}

			static int Time (IntPtr self, IntPtr time)
			{
				Marshal.Copy (new short[] { 2020, 2, 1, 3, 4, 5, 6, 7 }, 0, time, 8);
				return 0;
			}

			static int Property (IntPtr self, IntPtr key, IntPtr variant)
			{
				int id = Marshal.ReadInt32 (key, 16);
				if (id == 6 || id == 7) {
					Marshal.WriteInt16 (variant, (short) VarEnum.VT_R8);
					Marshal.WriteInt64 (variant, 8, BitConverter.DoubleToInt64Bits (id == 6 ? 10 : 90));
					return 0;
				}
				if (id == 25 || id == 28) {
					Marshal.WriteInt16 (variant, (short) VarEnum.VT_LPWSTR);
					Marshal.WriteIntPtr (variant, 8, Marshal.StringToCoTaskMemUni (id == 25 ? "Brussels" : "BE"));
					return 0;
				}
				return unchecked ((int) 0x80070490);
			}
		}
	}
}
