using System;
using System.Data.OleDb;
using NUnit.Framework;

namespace MonoTests.System.Data.OleDb
{
	[TestFixture]
	public class OleDbStubsTest
	{
		// The finalizers call Dispose: an exception there ends the process.
		[Test]
		public void Dispose ()
		{
			new OleDbCommand ().Dispose ();
			new OleDbDataAdapter ().Dispose ();
		}
	}
}
