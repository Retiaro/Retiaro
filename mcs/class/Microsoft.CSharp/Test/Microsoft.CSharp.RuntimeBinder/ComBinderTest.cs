//
// ComBinderTest.cs - dynamic on COM objects
//
// Authors:
//   Piery Garot <piery@garot.net>
//

using System;
using System.Runtime.InteropServices;
using Microsoft.CSharp.RuntimeBinder;
using MonoTests.Helpers;
using NUnit.Framework;

namespace MonoTests.Microsoft.CSharp.RuntimeBinder
{
	[TestFixture]
	public class ComBinderTest
	{
		DispatchObject com;
		dynamic obj;

		[SetUp]
		public void SetUp ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("COM needs Windows.");
			com = new DispatchObject ();
			obj = com.Object;
		}

		[TearDown]
		public void TearDown ()
		{
			if (com != null)
				com.Release ();
		}

		[Test]
		public void Method ()
		{
			object r = obj.Echo (5);
			Assert.AreEqual (5, r, "#1");
			Assert.AreEqual ("1:3(3)", com.TakeLog (), "#2");
			r = obj.Echo ("x", b: 2.5);
			Assert.AreEqual ("x", r, "#3");
			Assert.AreEqual ("1:3([1]5,8)", com.TakeLog (), "#4");
			int i = obj.Echo (7);
			Assert.AreEqual (7, i, "#5");
		}

		[Test]
		public void Property ()
		{
			obj.Prop = 5;
			object r = obj.Prop;
			Assert.AreEqual (5, r, "#1");
			Assert.AreEqual ("2:4([-3]3) 2:3()", com.TakeLog (), "#2");
			obj.Prop = com.Object;
			Assert.AreEqual ("2:8([-3]9)", com.TakeLog (), "#3");
			obj [1] = 2;
			Assert.AreEqual ("0:4([-3]3,3)", com.TakeLog (), "#4");
			r = obj [3];
			Assert.AreEqual (3, r, "#5");
			Assert.AreEqual ("0:3(3)", com.TakeLog (), "#6");
		}

		[Test]
		public void ByRef ()
		{
			int i = 1;
			obj.ByRef (ref i);
			Assert.AreEqual (101, i, "#1");
			Assert.AreEqual ("3:3(4003)", com.TakeLog (), "#2");
		}

		[Test]
		public void TypeInfo ()
		{
			dynamic d = Activator.CreateInstance (Type.GetTypeFromProgID ("Scripting.Dictionary", true));
			d.Add ("a", 1);
			d ["b"] = 2;
			string keys = "";
			foreach (var key in d)
				keys += key;
			Assert.AreEqual ("ab", keys, "#1");
			Assert.AreEqual (2, (int) d.Count, "#2");
			Assert.AreEqual (2, (int) d.Item ["b"], "#3");
		}

		[Test]
		public void Errors ()
		{
			try {
				obj.Missing ();
				Assert.Fail ("#1");
			} catch (RuntimeBinderException) {
			}

			try {
				obj.Fail ();
				Assert.Fail ("#2");
			} catch (COMException e) {
				Assert.AreEqual (unchecked ((int) 0x800A0BAD), e.ErrorCode, "#3");
				Assert.AreEqual ("The text", e.Message, "#4");
			}
		}
	}
}
