//
// QualificationDataItem.cs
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

namespace System.AddIn.Hosting
{
	[Serializable]
	public struct QualificationDataItem
	{
		readonly AddInSegmentType segment;
		readonly string name;
		readonly string value;

		internal QualificationDataItem (AddInSegmentType segment, string name, string value)
		{
			this.segment = segment;
			this.name = name;
			this.value = value;
		}

		public AddInSegmentType Segment {
			get { return segment; }
		}

		public string Name {
			get { return name; }
		}

		public string Value {
			get { return value; }
		}

		public override bool Equals (object obj)
		{
			return obj is QualificationDataItem && this == (QualificationDataItem) obj;
		}

		public override int GetHashCode ()
		{
			return (int) segment ^ (name ?? String.Empty).GetHashCode () ^ ((value ?? String.Empty).GetHashCode () << 1);
		}

		public static bool operator == (QualificationDataItem item1, QualificationDataItem item2)
		{
			return item1.segment == item2.segment && item1.name == item2.name && item1.value == item2.value;
		}

		public static bool operator != (QualificationDataItem item1, QualificationDataItem item2)
		{
			return !(item1 == item2);
		}
	}
}
