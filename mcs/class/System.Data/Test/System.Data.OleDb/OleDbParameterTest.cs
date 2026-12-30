// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

#if !NO_OLEDB

using System;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Data;
using System.Data.OleDb;

using NUnit.Framework;

namespace MonoTests.System.Data.OleDb
{
	[TestFixture]
	public class OleDbParameterTest
	{
		static void CheckInferred (object value, OleDbType oleDbType, DbType dbType, int size)
		{
			var p = new OleDbParameter ("p", value);
			string name = value == null ? "null" : value.GetType ().Name;
			Assert.AreEqual (oleDbType, p.OleDbType, name + " OleDbType");
			Assert.AreEqual (dbType, p.DbType, name + " DbType");
			Assert.AreEqual (size, p.Size, name + " Size");
		}

		[Test]
		public void InferTypeFromValue ()
		{
			CheckInferred (null, OleDbType.VarWChar, DbType.String, 0);
			CheckInferred (DBNull.Value, OleDbType.VarWChar, DbType.String, 0);
			CheckInferred ('c', OleDbType.Char, DbType.AnsiStringFixedLength, 1);
			CheckInferred ("s", OleDbType.VarWChar, DbType.String, 1);
			CheckInferred (1, OleDbType.Integer, DbType.Int32, 0);
			CheckInferred ((byte) 1, OleDbType.UnsignedTinyInt, DbType.Byte, 1);
			CheckInferred (1UL, OleDbType.UnsignedBigInt, DbType.UInt64, 0);
			CheckInferred (true, OleDbType.Boolean, DbType.Boolean, 0);
			CheckInferred (Guid.Empty, OleDbType.Guid, DbType.Guid, 0);
			CheckInferred (new DateTime (2020, 1, 2), OleDbType.DBTimeStamp, DbType.DateTime, 0);
			CheckInferred (new TimeSpan (1, 2, 3), OleDbType.DBTime, DbType.Time, 0);
			CheckInferred (new byte [1], OleDbType.VarBinary, DbType.Binary, 1);
			CheckInferred (new object (), OleDbType.Variant, DbType.Object, 0);
			CheckInferred (DayOfWeek.Friday, OleDbType.Integer, DbType.Int32, 0);
		}

		[Test]
		public void InferPrecisionAndScale ()
		{
			var p = new OleDbParameter ("p", 1.5m);
			Assert.AreEqual (OleDbType.Decimal, p.OleDbType, "#1");
			Assert.AreEqual (2, p.Precision, "#2");
			Assert.AreEqual (1, p.Scale, "#3");
		}

		[Test]
		public void SetDbType ()
		{
			var p = new OleDbParameter ();
			p.DbType = DbType.Date;
			Assert.AreEqual (OleDbType.DBDate, p.OleDbType, "#1");
			p.DbType = DbType.AnsiStringFixedLength;
			Assert.AreEqual (OleDbType.Char, p.OleDbType, "#2");
			p.DbType = DbType.Xml;
			Assert.AreEqual (OleDbType.VarWChar, p.OleDbType, "#3");
			try {
				p.DbType = DbType.DateTime2;
				Assert.Fail ("#4");
			} catch (ArgumentException ex) {
				Assert.AreEqual (typeof (ArgumentException), ex.GetType (), "#5");
			}
			p.ResetDbType ();
			Assert.AreEqual (OleDbType.VarWChar, p.OleDbType, "#6");
		}

		[Test]
		public void SetOleDbType ()
		{
			var p = new OleDbParameter ();
			p.OleDbType = OleDbType.Filetime;
			Assert.AreEqual (DbType.DateTime, p.DbType, "#1");
			p.OleDbType = OleDbType.VarNumeric;
			Assert.AreEqual (DbType.VarNumeric, p.DbType, "#2");
			Assert.Throws<ArgumentOutOfRangeException> (() => p.OleDbType = (OleDbType) 999, "#3");
		}

		[Test]
		public void InvalidValues ()
		{
			var p = new OleDbParameter ();
			Assert.Throws<ArgumentOutOfRangeException> (() => p.Direction = (ParameterDirection) 8, "#1");
			Assert.Throws<ArgumentException> (() => p.Size = -2, "#2");
		}

		[Test]
		public void Clone ()
		{
			var p = new OleDbParameter ("a", OleDbType.Decimal, 5, ParameterDirection.Output, true, 7, 2, "src", DataRowVersion.Original, 3);
			var c = (OleDbParameter) ((ICloneable) p).Clone ();
			Assert.AreEqual ("a", c.ParameterName, "#1");
			Assert.AreEqual (OleDbType.Decimal, c.OleDbType, "#2");
			Assert.AreEqual (5, c.Size, "#3");
			Assert.AreEqual (ParameterDirection.Output, c.Direction, "#4");
			Assert.IsTrue (c.IsNullable, "#5");
			Assert.AreEqual (7, c.Precision, "#6");
			Assert.AreEqual (2, c.Scale, "#7");
			Assert.AreEqual ("src", c.SourceColumn, "#8");
			Assert.AreEqual (DataRowVersion.Original, c.SourceVersion, "#9");
			Assert.AreEqual (3, c.Value, "#10");
		}

		[Test]
		public void Converter ()
		{
			TypeConverter converter = TypeDescriptor.GetConverter (typeof (OleDbParameter));
			Assert.IsTrue (converter.CanConvertTo (typeof (InstanceDescriptor)), "#1");
			var descriptor = (InstanceDescriptor) converter.ConvertTo (new OleDbParameter ("a", OleDbType.Integer), typeof (InstanceDescriptor));
			var p = (OleDbParameter) descriptor.Invoke ();
			Assert.AreEqual ("a", p.ParameterName, "#2");
			Assert.AreEqual (OleDbType.Integer, p.OleDbType, "#3");
		}
	}
}

#endif
