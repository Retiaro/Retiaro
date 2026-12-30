//
// PipelineCache.cs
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
using System.IO;
using System.Linq;
using System.Threading;

namespace System.AddIn.Hosting
{
	sealed class PipelineCache
	{
		const string Header = "AddInStore 2";
		const int SerializedOffset = 12;
		static readonly byte[] serializedHeader = { 0, 1, 0, 0, 0, 255, 255, 255, 255 };

		public readonly Dictionary<string, long> Files = new Dictionary<string, long> (StringComparer.OrdinalIgnoreCase);
		public PipelineSegment[] Segments = new PipelineSegment [0];
		public bool IsIncomplete;

		public static PipelineCache Load (string path)
		{
			byte[] data = ReadFile (path);
			if (data.Skip (SerializedOffset).Take (serializedHeader.Length).SequenceEqual (serializedHeader))
				return null;

			string root = Path.GetDirectoryName (path);
			try {
				using (BinaryReader reader = new BinaryReader (new MemoryStream (data))) {
					if (reader.ReadString () != Header)
						throw new InvalidDataException ();
					PipelineCache cache = new PipelineCache ();
					cache.IsIncomplete = reader.ReadBoolean ();
					for (int i = reader.ReadInt32 (); i > 0; i--) {
						string file = Path.Combine (root, reader.ReadString ());
						cache.Files [file] = reader.ReadInt64 ();
					}
					cache.Segments = new PipelineSegment [reader.ReadInt32 ()];
					for (int i = 0; i < cache.Segments.Length; i++)
						cache.Segments [i] = ReadSegment (reader, root);
					return cache;
				}
			} catch (Exception) {
				throw new InvalidOperationException (String.Format ("The add-in cache file \"{0}\" is corrupted. Rebuild it with AddInStore.Rebuild.", path));
			}
		}

		static byte[] ReadFile (string path)
		{
			for (int attempt = 1; ; attempt++) {
				try {
					return File.ReadAllBytes (path);
				} catch (IOException) when (attempt < 10 && File.Exists (path)) {
					Thread.Sleep (50);
				}
			}
		}

		public void Save (string path)
		{
			string root = Path.GetDirectoryName (path);
			MemoryStream stream = new MemoryStream ();
			using (BinaryWriter writer = new BinaryWriter (stream)) {
				writer.Write (Header);
				writer.Write (IsIncomplete);
				writer.Write (Files.Count);
				foreach (KeyValuePair<string, long> file in Files) {
					writer.Write (GetRelativePath (file.Key, root));
					writer.Write (file.Value);
				}
				writer.Write (Segments.Length);
				foreach (PipelineSegment segment in Segments)
					WriteSegment (writer, segment, root);
			}
			File.WriteAllBytes (path, stream.ToArray ());
		}

		static string GetRelativePath (string file, string root)
		{
			return file.Substring (root.Length).TrimStart (new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar });
		}

		static PipelineSegment ReadSegment (BinaryReader reader, string root)
		{
			PipelineSegment segment = new PipelineSegment ();
			segment.Kind = (AddInSegmentType) reader.ReadInt32 ();
			segment.Type = ReadType (reader);
			segment.Type.Location = Path.Combine (root, reader.ReadString ());
			segment.Bases = ReadTypes (reader);
			segment.Accepts = ReadTypes (reader);
			segment.QualificationData = new KeyValuePair<string, string> [reader.ReadInt32 ()];
			for (int i = 0; i < segment.QualificationData.Length; i++) {
				string name = ReadText (reader);
				segment.QualificationData [i] = new KeyValuePair<string, string> (name, ReadText (reader));
			}
			segment.Name = ReadText (reader);
			segment.Publisher = ReadText (reader);
			segment.Version = ReadText (reader);
			segment.Description = ReadText (reader);
			return segment;
		}

		static void WriteSegment (BinaryWriter writer, PipelineSegment segment, string root)
		{
			writer.Write ((int) segment.Kind);
			WriteType (writer, segment.Type);
			writer.Write (GetRelativePath (segment.Type.Location, root));
			WriteTypes (writer, segment.Bases);
			WriteTypes (writer, segment.Accepts);
			writer.Write (segment.QualificationData.Length);
			foreach (KeyValuePair<string, string> item in segment.QualificationData) {
				WriteText (writer, item.Key);
				WriteText (writer, item.Value);
			}
			WriteText (writer, segment.Name);
			WriteText (writer, segment.Publisher);
			WriteText (writer, segment.Version);
			WriteText (writer, segment.Description);
		}

		static PipelineType ReadType (BinaryReader reader)
		{
			string assembly = reader.ReadString ();
			return new PipelineType (assembly, reader.ReadString (), null);
		}

		static void WriteType (BinaryWriter writer, PipelineType type)
		{
			writer.Write (type.AssemblyName);
			writer.Write (type.FullName);
		}

		static PipelineType[] ReadTypes (BinaryReader reader)
		{
			PipelineType[] types = new PipelineType [reader.ReadInt32 ()];
			for (int i = 0; i < types.Length; i++)
				types [i] = ReadType (reader);
			return types;
		}

		static void WriteTypes (BinaryWriter writer, PipelineType[] types)
		{
			writer.Write (types.Length);
			foreach (PipelineType type in types)
				WriteType (writer, type);
		}

		static string ReadText (BinaryReader reader)
		{
			return reader.ReadBoolean () ? reader.ReadString () : null;
		}

		static void WriteText (BinaryWriter writer, string text)
		{
			writer.Write (text != null);
			if (text != null)
				writer.Write (text);
		}
	}
}
