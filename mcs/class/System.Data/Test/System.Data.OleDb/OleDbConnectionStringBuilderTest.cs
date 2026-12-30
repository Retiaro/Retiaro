// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

#if !NO_OLEDB

using System;
using System.Collections.Generic;
using System.Data.OleDb;

using NUnit.Framework;

namespace MonoTests.System.Data.OleDb
{
	[TestFixture]
	public class OleDbConnectionStringBuilderTest
	{
		[Test]
		public void Defaults ()
		{
			var b = new OleDbConnectionStringBuilder ();
			Assert.AreEqual ("", b.ConnectionString, "#1");
			Assert.AreEqual ("", b.Provider, "#2");
			Assert.AreEqual ("", b.DataSource, "#3");
			Assert.AreEqual ("", b.FileName, "#4");
			Assert.AreEqual (-13, b.OleDbServices, "#5");
			Assert.IsFalse (b.PersistSecurityInfo, "#6");
		}

		[Test]
		public void SetProperties ()
		{
			var b = new OleDbConnectionStringBuilder ();
			b.Provider = "p";
			b.DataSource = "a;b";
			b.PersistSecurityInfo = true;
			b.OleDbServices = -4;
			Assert.AreEqual ("Provider=p;Data Source=\"a;b\";Persist Security Info=True;OLE DB Services=-4", b.ConnectionString, "#1");
			Assert.IsTrue (b.Remove ("OLE DB Services"), "#2");
			Assert.AreEqual (-13, b.OleDbServices, "#3");
			b.Clear ();
			Assert.AreEqual ("", b.ConnectionString, "#4");
			Assert.AreEqual ("", b.Provider, "#5");
		}

		[Test]
		public void Parse ()
		{
			var b = new OleDbConnectionStringBuilder ("data source=x;whatever=1");
			Assert.AreEqual ("x", b.DataSource, "#1");
			Assert.AreEqual ("1", b ["Whatever"], "#2");
			Assert.IsTrue (b.ContainsKey ("Provider"), "#3");
			Assert.Throws<ArgumentException> (() => new OleDbConnectionStringBuilder ("garbage"), "#4");
		}
	}
}

#endif
