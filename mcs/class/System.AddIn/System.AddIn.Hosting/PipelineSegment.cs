//
// PipelineSegment.cs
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

using System.Collections.Generic;
using System.Linq;

namespace System.AddIn.Hosting
{
	[Serializable]
	sealed class PipelineType
	{
		public string AssemblyName;
		public string FullName;
		public string Location;

		public PipelineType (string assemblyName, string fullName, string location)
		{
			AssemblyName = assemblyName;
			FullName = fullName;
			Location = location;
		}

		public PipelineType (Type type)
			: this (type.Assembly.FullName, type.FullName, null)
		{
		}

		public string AssemblyQualifiedName {
			get { return FullName + ", " + AssemblyName; }
		}

		public bool IsSame (PipelineType other)
		{
			return other != null && FullName == other.FullName && AssemblyName == other.AssemblyName;
		}
	}

	[Serializable]
	sealed class PipelineSegment
	{
		public AddInSegmentType Kind;
		public PipelineType Type;
		public PipelineType[] Bases;
		public PipelineType[] Accepts;
		public KeyValuePair<string, string>[] QualificationData;
		public string Name;
		public string Publisher;
		public string Version;
		public string Description;

		public bool IsBasedOn (PipelineType type)
		{
			return Bases.Any (type.IsSame);
		}

		public bool CanUse (PipelineSegment segment)
		{
			if (Accepts.Any (segment.Type.IsSame))
				return true;
			return segment.Kind == AddInSegmentType.AddInView && segment.Accepts.Any (type => Accepts.Any (type.IsSame));
		}

		public bool IsSame (PipelineSegment other)
		{
			return Kind == other.Kind && Type.IsSame (other.Type) && Type.Location == other.Type.Location;
		}
	}
}
