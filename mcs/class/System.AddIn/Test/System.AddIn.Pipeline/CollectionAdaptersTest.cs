//
// CollectionAdaptersTest.cs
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
using System.AddIn.Pipeline;
using System.Collections.Generic;
using System.Linq;

using NUnit.Framework;

namespace MonoTests.System.AddIn.Pipeline
{
	[TestFixture]
	public class CollectionAdaptersTest
	{
		[Test]
		public void Convert ()
		{
			List<int> source = new List<int> { 1, 2 };
			IListContract<string> contract = CollectionAdapters.ToIListContract<int, string> (source, x => "n" + x, x => Int32.Parse (x.Substring (1)));
			IList<long> list = CollectionAdapters.ToIList<string, long> (contract, x => Int64.Parse (x.Substring (1)) * 10, x => "n" + x / 10);
			list.Add (30);
			Assert.AreEqual (3, source [2]);
			Assert.AreEqual ("n3", contract.GetItem (2));
			Assert.IsTrue (list.SequenceEqual (new long[] { 10, 20, 30 }));
			Assert.AreEqual (1, list.IndexOf (20));
			Assert.IsTrue (list.Remove (10));
			Assert.IsTrue (source.SequenceEqual (new[] { 2, 3 }));
		}

		[Test]
		public void InvalidArguments ()
		{
			Assert.IsNull (CollectionAdapters.ToIList<int> (null));
			Assert.IsNull (CollectionAdapters.ToIListContract<int> (null));
			Assert.Throws<ArgumentNullException> (() => CollectionAdapters.ToIListContract<int, string> (new List<int> (), null, null));
			IList<int> list = CollectionAdapters.ToIList (CollectionAdapters.ToIListContract<int> (new[] { 1, 2 }));
			Assert.IsTrue (list.IsReadOnly);
			Assert.Throws<NotSupportedException> (() => list.Add (3));
			Assert.Throws<ArgumentNullException> (() => list.CopyTo (null, 0));
			Assert.Throws<ArgumentOutOfRangeException> (() => list.CopyTo (new int [1], 0));
			Assert.Throws<ArgumentOutOfRangeException> (() => list.CopyTo (new int [5], -1));
		}
	}
}
