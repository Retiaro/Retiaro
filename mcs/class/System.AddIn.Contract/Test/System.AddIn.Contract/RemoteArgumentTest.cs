//
// RemoteArgumentTest.cs
//
// Author:
//	Piery Garot (piery@garot.net)
//
// Copyright (C) 2026 Piery Garot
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
using System.AddIn.Contract;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization.Formatters.Binary;

using NUnit.Framework;

namespace MonoTests.System.AddIn.Contract
{
	[TestFixture]
	public class RemoteArgumentTest
	{
		[Test]
		public void Default ()
		{
			RemoteArgument argument = new RemoteArgument ();
			Assert.AreEqual (RemoteArgumentKind.Missing, argument.RemoteArgumentKind);
			Assert.AreEqual (TypeCode.Empty, argument.TypeCode);
			Assert.IsFalse (argument.IsByRef);
			Assert.AreSame (Missing.Value, argument.MissingValue);
			Assert.Throws<InvalidOperationException> (() => argument.Int32Value.ToString ());
		}

		[Test]
		public void Intrinsic ()
		{
			RemoteArgument argument = RemoteArgument.CreateRemoteArgument (5);
			Assert.AreEqual (RemoteArgumentKind.Intrinsic, argument.RemoteArgumentKind);
			Assert.AreEqual (TypeCode.Int32, argument.TypeCode);
			Assert.AreEqual (5, argument.Int32Value);
			Assert.Throws<InvalidOperationException> (() => argument.StringValue.ToString ());
			Assert.AreEqual (true, RemoteArgument.CreateRemoteArgument (2, false, TypeCode.Boolean).BooleanValue);
			Assert.IsTrue (RemoteArgument.CreateRemoteArgument (5, true).IsByRef);
			Assert.IsTrue (new RemoteArgument (DBNull.Value, true).IsByRef);
			Assert.IsFalse (RemoteArgument.CreateRemoteArgument (DBNull.Value, true).IsByRef);
			Assert.AreEqual ("Friday", RemoteArgument.CreateRemoteArgument (DayOfWeek.Friday, false, TypeCode.String).StringValue);
		}

		[Test]
		public void ArrayArgument ()
		{
			int[] array = { 1 };
			RemoteArgument argument = RemoteArgument.CreateRemoteArgument (array);
			Assert.AreEqual (RemoteArgumentKind.IntrinsicArray, argument.RemoteArgumentKind);
			Assert.AreEqual (TypeCode.Int32, argument.TypeCode);
			Assert.AreSame (array, argument.ArrayValue);
			Assert.Throws<ArgumentException> (() => RemoteArgument.CreateRemoteArgument (new object [1]));
			Assert.Throws<ArgumentException> (() => RemoteArgument.CreateRemoteArgument (array, false, TypeCode.String));
		}

		[Test]
		public void OnlyByRefCanChange ()
		{
			RemoteArgument argument = new RemoteArgument (1);
			Assert.Throws<InvalidOperationException> (() => argument.Int32Value = 2);
			argument.IsByRef = true;
			argument.Int32Value = 2;
			Assert.AreEqual (2, argument.Int32Value);
			Assert.Throws<InvalidOperationException> (() => argument.StringValue = "a");
		}

		[Test]
		public void InvalidValues ()
		{
			Assert.Throws<ArgumentNullException> (() => RemoteArgument.CreateRemoteArgument (null));
			Assert.Throws<ArgumentException> (() => RemoteArgument.CreateRemoteArgument (new object ()));
			Assert.Throws<ArgumentException> (() => RemoteArgument.CreateRemoteArgument (Missing.Value));
			Assert.Throws<NotSupportedException> (() => RemoteArgument.CreateRemoteArgument (1, false, TypeCode.DBNull));
			Assert.Throws<ArgumentException> (() => new RemoteArgument (RemoteArgumentKind.Contract, TypeCode.Int32));
			Assert.Throws<ArgumentException> (() => new RemoteArgument (RemoteArgumentKind.Intrinsic, TypeCode.Object));
			Assert.Throws<ArgumentNullException> (() => new RemoteArgument ((Array) null));
		}

		[Test]
		public void Serialization ()
		{
			MemoryStream stream = new MemoryStream ();
			BinaryFormatter formatter = new BinaryFormatter ();
			formatter.Serialize (stream, new RemoteArgument ("text", true));
			stream.Position = 0;
			RemoteArgument argument = (RemoteArgument) formatter.Deserialize (stream);
			Assert.AreEqual ("text", argument.StringValue);
			Assert.IsTrue (argument.IsByRef);
		}
	}
}
