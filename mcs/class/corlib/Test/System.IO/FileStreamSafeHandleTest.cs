// FileStreamSafeHandleTests.cs - Test Cases for System.IO.FileStream class
//
// Authors:
// 	Marcos Henrich (marcos.henrich@xamarin.com)
//
// Copyright 2015 Xamarin Inc (http://www.xamarin.com).
// 

using System;
using System.IO;
using System.Security.AccessControl;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using NUnit.Framework;
using MonoTests.Helpers;

namespace MonoTests.System.IO
{
	[TestFixture]
	public class FileStreamWithClosedSafeHandleTests
	{
#if !MOBILE
		private FileStream GetFileStreamWithClosedHandle ()
		{
			var fs1 = new FileStream ("test2", FileMode.OpenOrCreate);
			var fs2 = new FileStream (fs1.SafeFileHandle, FileAccess.Read);
			fs1.Close ();

			return fs2;
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void GetLength ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			var l = fs.Length;
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void GetPosition ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			var p = fs.Position;
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void SetPosition ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.Position = 3;
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void GetAccessControl ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.GetAccessControl ();
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void SetAccessControl ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.SetAccessControl (new FileSecurity ());
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void Flush ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.Flush (false);
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void SetLength ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.SetLength (20);
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void Read ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.Read (new byte [2], 0, 1);
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void Seek ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.Seek (0, SeekOrigin.Begin);
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void Write ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.Write (new byte [2], 0, 1);
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void ReadByte ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.ReadByte ();
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void WriteByte ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.WriteByte (0);
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void Lock ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.Lock (0, 1);
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void UnLock ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.Unlock (0, 1);
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void ReadAsync ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.ReadAsync (new byte [2], 0, 1);
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void WriteAsync ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.WriteAsync (new byte [2], 0, 1);
		}

		[Test]
		[ExpectedException (typeof (ObjectDisposedException))]
		public void FlushAsync ()
		{
			var fs = GetFileStreamWithClosedHandle ();

			fs.FlushAsync (new CancellationToken ());
		}
#endif
	}

	[TestFixture]
	public class FileStreamSafeHandleOwnerTests
	{
#if !MOBILE
		string path;

		[SetUp]
		public void SetUp ()
		{
			path = Path.GetTempFileName ();
		}

		[TearDown]
		public void TearDown ()
		{
			File.Delete (path);
		}

		FileStream OpenShared ()
		{
			return new FileStream (path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
		}

		void OpenExclusive ()
		{
			new FileStream (path, FileMode.Open, FileAccess.ReadWrite, FileShare.None).Close ();
		}

		static void WaitUntilClosed (SafeFileHandle handle)
		{
			for (int i = 0; i < 50 && !handle.IsClosed; i++) {
				GC.Collect ();
				GC.WaitForPendingFinalizers ();
				Thread.Sleep (10);
			}
			Assert.IsTrue (handle.IsClosed, "handle closed");
		}

		[Test]
		public void CloseClosesSafeFileHandle ()
		{
			using (var first = OpenShared ()) {
				var handle = first.SafeFileHandle;
				var second = new FileStream (handle, FileAccess.ReadWrite);
				second.WriteByte (65);
				second.Close ();

				Assert.IsTrue (handle.IsClosed, "#1");
				OpenExclusive ();
			}
			Assert.AreEqual ("A", File.ReadAllText (path), "#2");
		}

		[Test]
		public void CloseSafeFileHandleThatDoesNotOwn ()
		{
			using (var first = OpenShared ()) {
				var handle = new SafeFileHandle (first.Handle, false);
				var second = new FileStream (handle, FileAccess.ReadWrite);
				second.WriteByte (65);
				second.Close ();

				Assert.IsTrue (handle.IsClosed, "#1");
				first.Seek (0, SeekOrigin.End);
				first.WriteByte (66);
			}
			Assert.AreEqual ("AB", File.ReadAllText (path), "#2");
		}

#pragma warning disable 618
		[Test]
		public void CloseIntPtrThatIsNotOwned ()
		{
			using (var first = OpenShared ()) {
				var second = new FileStream (first.Handle, FileAccess.ReadWrite, false);
				second.WriteByte (65);
				second.Close ();

				first.Seek (0, SeekOrigin.End);
				first.WriteByte (66);
			}
			Assert.AreEqual ("AB", File.ReadAllText (path), "#1");
		}
#pragma warning restore 618

		[Test]
		public void SafeFileHandleOfPathStreamClosesFile ()
		{
			using (var stream = OpenShared ()) {
				stream.SafeFileHandle.Close ();
				OpenExclusive ();
			}
		}

		[Test]
		public void CloseWaitsForReferencesOnHandle ()
		{
			var stream = OpenShared ();
			var handle = stream.SafeFileHandle;
			bool added = false;
			handle.DangerousAddRef (ref added);
			stream.Close ();

			Assert.Throws<IOException> (() => OpenExclusive (), "#1");
			handle.DangerousRelease ();
			OpenExclusive ();
		}

		[Test]
		[Category ("MultiThreaded")]
		public void FinalizerWritesAndClosesPathStream ()
		{
			FinalizerHelpers.PerformNoPinAction (delegate () {
				OpenShared ().WriteByte (65);
			});
			for (int i = 0; i < 50 && new FileInfo (path).Length == 0; i++) {
				GC.Collect ();
				GC.WaitForPendingFinalizers ();
				Thread.Sleep (10);
			}
			GC.WaitForPendingFinalizers ();

			OpenExclusive ();
			Assert.AreEqual ("A", File.ReadAllText (path), "#1");
		}

		[Test]
		[Category ("MultiThreaded")]
		public void FinalizerClosesHandleWhenConstructorFails ()
		{
			using (var first = OpenShared ()) {
				var handle = first.SafeFileHandle;
				FinalizerHelpers.PerformNoPinAction (delegate () {
					try {
						new FileStream (handle, (FileAccess) 0);
					} catch (ArgumentOutOfRangeException) {
					}
				});
				WaitUntilClosed (handle);
				OpenExclusive ();
			}
		}

		[Test]
		[Category ("MultiThreaded")]
		public void FinalizerClosesSafeFileHandle ()
		{
			using (var first = OpenShared ()) {
				var handle = first.SafeFileHandle;
				FinalizerHelpers.PerformNoPinAction (delegate () {
					new FileStream (handle, FileAccess.ReadWrite).WriteByte (65);
				});
				WaitUntilClosed (handle);
				OpenExclusive ();
			}
			Assert.AreEqual ("A", File.ReadAllText (path), "#1");
		}
#endif
	}
}
