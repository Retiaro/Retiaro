//
// AddInStore.cs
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
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Security;

namespace System.AddIn.Hosting
{
	public static class AddInStore
	{
		const string PipelineStoreName = "PipelineSegments.store";
		const string AddInStoreName = "AddIns.store";
		const string AddInFolder = "AddIns";

		static readonly string[] segmentFolders = { "HostSideAdapters", "Contracts", "AddInSideAdapters", "AddInViews" };
		static readonly AddInSegmentType[] segmentKinds = {
			AddInSegmentType.HostSideAdapter, AddInSegmentType.Contract, AddInSegmentType.AddInSideAdapter, AddInSegmentType.AddInView
		};

		public static string[] Update (PipelineStoreLocation location)
		{
			return Update (GetPath (location));
		}

		public static string[] Update (string pipelineRootFolderPath)
		{
			return Refresh (GetFolder (pipelineRootFolderPath, "pipelineRootFolderPath"), false);
		}

		public static string[] Rebuild (PipelineStoreLocation location)
		{
			return Rebuild (GetPath (location));
		}

		public static string[] Rebuild (string pipelineRootFolderPath)
		{
			return Refresh (GetFolder (pipelineRootFolderPath, "pipelineRootFolderPath"), true);
		}

		public static string[] UpdateAddIns (string addInsFolderPath)
		{
			List<string> warnings = new List<string> ();
			RefreshAddIns (GetFolder (addInsFolderPath, "addInsFolderPath"), new string [0], false, warnings);
			return warnings.ToArray ();
		}

		public static string[] RebuildAddIns (string addInsFolderPath)
		{
			if (!String.IsNullOrEmpty (addInsFolderPath) && !Directory.Exists (addInsFolderPath))
				throw new SecurityException (String.Format ("The folder \"{0}\" cannot be read.", addInsFolderPath));
			List<string> warnings = new List<string> ();
			RefreshAddIns (GetFolder (addInsFolderPath, "addInsFolderPath"), new string [0], true, warnings);
			return warnings.ToArray ();
		}

		public static Collection<AddInToken> FindAddIns (Type hostViewOfAddIn, PipelineStoreLocation location)
		{
			return FindAddIns (hostViewOfAddIn, GetPath (location));
		}

		public static Collection<AddInToken> FindAddIns (Type hostViewOfAddIn, PipelineStoreLocation location, params string[] addInFolderPaths)
		{
			return FindAddIns (hostViewOfAddIn, GetPath (location), addInFolderPaths);
		}

		public static Collection<AddInToken> FindAddIns (Type hostViewOfAddIn, string pipelineRootFolderPath, params string[] addInFolderPaths)
		{
			if (hostViewOfAddIn == null)
				throw new ArgumentNullException ("hostViewOfAddIn");
			string root = GetFolder (pipelineRootFolderPath, "pipelineRootFolderPath");

			GetSegmentFolders (root);
			PipelineSegment[] pipeline = LoadPipeline (root);
			List<PipelineSegment> addIns = new List<PipelineSegment> ();
			string folder = Path.Combine (root, AddInFolder);
			if (Directory.Exists (folder))
				addIns.AddRange (LoadAddIns (folder, root));
			if (addInFolderPaths != null) {
				foreach (string path in addInFolderPaths)
					addIns.AddRange (LoadAddIns (GetFolder (path, "addInPath"), root));
			}
			return Combine (hostViewOfAddIn, root, pipeline, addIns);
		}

		public static Collection<AddInToken> FindAddIn (Type hostViewOfAddIn, string pipelineRootFolderPath, string addInFilePath, string addInTypeName)
		{
			if (hostViewOfAddIn == null)
				throw new ArgumentNullException ("hostViewOfAddIn");
			if (addInFilePath == null)
				throw new ArgumentNullException ("addInFilePath");
			if (addInTypeName == null)
				throw new ArgumentNullException ("addInTypeName");
			string root = GetFolder (pipelineRootFolderPath, "pipelineRootFolderPath");
			if (addInFilePath.Length == 0)
				throw new ArgumentException ("The path is empty.", "addInFilePath");
			if (addInTypeName.Length == 0)
				throw new ArgumentException ("The name is empty.", "addInTypeName");
			if (!File.Exists (addInFilePath))
				throw new FileNotFoundException (String.Format ("The file \"{0}\" does not exist.", addInFilePath), addInFilePath);

			PipelineSegment[] pipeline = LoadPipeline (root);
			string file = Path.GetFullPath (addInFilePath);
			PipelineSegment addIn = PipelineReader.ReadAddIn (file, addInTypeName, GetAssemblies (Path.GetDirectoryName (file)).Concat (GetPipelineFiles (root)).ToArray ());
			return Combine (hostViewOfAddIn, root, pipeline, new[] { addIn });
		}

		internal static string GetPath (PipelineStoreLocation location)
		{
			if (location != PipelineStoreLocation.ApplicationBase)
				throw new ArgumentException ("The location is unknown.", "location");
			return AppDomain.CurrentDomain.BaseDirectory;
		}

		internal static string GetFolder (string path, string parameter)
		{
			if (path == null)
				throw new ArgumentNullException (parameter);
			if (path.Length == 0)
				throw new ArgumentException ("The path is empty.", parameter == "pipelineRootFolderPath" ? parameter : null);
			string full = Path.GetFullPath (path);
			if (full.Length > Path.GetPathRoot (full).Length)
				full = full.TrimEnd (new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar });
			if (!Directory.Exists (full))
				throw new DirectoryNotFoundException (String.Format ("The folder \"{0}\" does not exist.", full));
			return full;
		}

		internal static IEnumerable<PipelineSegment> FindHostAdapters (PipelineType view, PipelineSegment[] pipeline)
		{
			return pipeline.Where (segment => segment.Kind == AddInSegmentType.HostSideAdapter && segment.IsBasedOn (view));
		}

		internal static PipelineSegment[] LoadPipeline (string root)
		{
			string path = Path.Combine (root, PipelineStoreName);
			if (!File.Exists (path))
				throw new InvalidOperationException (String.Format ("The add-in cache file \"{0}\" does not exist. Create it with AddInStore.Update or AddInStore.Rebuild.", path));
			PipelineCache cache = PipelineCache.Load (path);
			return cache != null && !cache.IsIncomplete ? cache.Segments : ReadPipeline (root, GetSegmentFiles (root), new List<string> ()).Segments;
		}

		static PipelineSegment[] LoadAddIns (string folder, string root)
		{
			string path = Path.Combine (folder, AddInStoreName);
			if (!File.Exists (path))
				return new PipelineSegment [0];
			PipelineCache cache = PipelineCache.Load (path);
			return cache != null && !cache.IsIncomplete ? cache.Segments : ReadAddIns (folder, GetPipelineFiles (root), new List<string> ()).Segments;
		}

		static Collection<AddInToken> Combine (Type view, string root, PipelineSegment[] pipeline, IEnumerable<PipelineSegment> addIns)
		{
			PipelineType viewType = new PipelineType (view);
			PipelineSegment[] views = pipeline.Where (segment => segment.Kind == AddInSegmentType.AddInView).ToArray ();
			var tokens =
				from hostAdapter in FindHostAdapters (viewType, pipeline)
				from contract in pipeline
				where contract.Kind == AddInSegmentType.Contract && hostAdapter.CanUse (contract)
				from addInAdapter in pipeline
				where addInAdapter.Kind == AddInSegmentType.AddInSideAdapter && addInAdapter.IsBasedOn (contract.Type)
				from addIn in addIns
				let addInView = FindView (addIn, views)
				where addInView != null && addInAdapter.CanUse (addInView)
				select new AddInToken (root, viewType, hostAdapter, contract, addInAdapter, addInView, addIn);
			return new Collection<AddInToken> (tokens.ToList ());
		}

		static PipelineSegment FindView (PipelineSegment addIn, PipelineSegment[] views)
		{
			return addIn.Bases.Select (type => views.FirstOrDefault (view => view.Type.IsSame (type))).FirstOrDefault (view => view != null);
		}

		static string[] Refresh (string root, bool rebuild)
		{
			List<string> warnings = new List<string> ();
			string[][] files = GetSegmentFiles (root);
			string path = Path.Combine (root, PipelineStoreName);
			if (rebuild || !IsCurrent (path, files.SelectMany (list => list)))
				ReadPipeline (root, files, warnings).Save (path);

			string folder = Path.Combine (root, AddInFolder);
			if (Directory.Exists (folder))
				RefreshAddIns (folder, files.SelectMany (list => list).ToArray (), rebuild, warnings);
			return warnings.ToArray ();
		}

		static void RefreshAddIns (string folder, string[] references, bool rebuild, List<string> warnings)
		{
			string path = Path.Combine (folder, AddInStoreName);
			if (rebuild || !IsCurrent (path, GetAddInFiles (folder)))
				ReadAddIns (folder, references, warnings).Save (path);
		}

		static PipelineCache ReadPipeline (string root, string[][] files, List<string> warnings)
		{
			PipelineCache cache = CreateCache (segmentKinds, files, GetAssemblies (root), warnings);
			if (cache.IsIncomplete)
				return cache;
			foreach (PipelineSegment segment in cache.Segments) {
				if (!IsConnected (segment, cache.Segments))
					warnings.Add (String.Format ("The pipeline segment \"{0}\" of kind {1} is not connected to another segment.", segment.Type.FullName, segment.Kind));
			}
			return cache;
		}

		static bool IsConnected (PipelineSegment segment, PipelineSegment[] pipeline)
		{
			IEnumerable<PipelineSegment> hostAdapters = pipeline.Where (s => s.Kind == AddInSegmentType.HostSideAdapter);
			IEnumerable<PipelineSegment> contracts = pipeline.Where (s => s.Kind == AddInSegmentType.Contract);
			IEnumerable<PipelineSegment> addInAdapters = pipeline.Where (s => s.Kind == AddInSegmentType.AddInSideAdapter);
			switch (segment.Kind) {
			case AddInSegmentType.HostSideAdapter:
				return contracts.Any (segment.CanUse);
			case AddInSegmentType.Contract:
				return hostAdapters.Any (s => s.CanUse (segment)) && addInAdapters.Any (s => s.IsBasedOn (segment.Type));
			case AddInSegmentType.AddInSideAdapter:
				return contracts.Any (s => segment.IsBasedOn (s.Type)) && pipeline.Any (s => s.Kind == AddInSegmentType.AddInView && segment.CanUse (s));
			default:
				return addInAdapters.Any (s => s.CanUse (segment));
			}
		}

		static PipelineCache ReadAddIns (string folder, string[] references, List<string> warnings)
		{
			return CreateCache (new[] { AddInSegmentType.AddIn }, new[] { GetAddInFiles (folder) }, references, warnings);
		}

		static PipelineCache CreateCache (AddInSegmentType[] kinds, string[][] files, string[] references, List<string> warnings)
		{
			PipelineCache cache = new PipelineCache ();
			foreach (string file in files.SelectMany (list => list))
				cache.Files [file] = GetStamp (file);
			cache.Segments = PipelineReader.Read (kinds, files, references, warnings, out cache.IsIncomplete);
			return cache;
		}

		static bool IsCurrent (string path, IEnumerable<string> files)
		{
			if (!File.Exists (path))
				return false;
			PipelineCache cache = PipelineCache.Load (path);
			if (cache == null || cache.IsIncomplete)
				return false;
			string[] list = files.ToArray ();
			long storeStamp = GetStamp (path);
			long stamp;
			return list.Length == cache.Files.Count && list.All (file => cache.Files.TryGetValue (file, out stamp) && stamp == GetStamp (file) && stamp <= storeStamp);
		}

		static long GetStamp (string file)
		{
			return File.GetLastWriteTimeUtc (file).Ticks;
		}

		static string[] GetSegmentFolders (string root)
		{
			string[] folders = segmentFolders.Select (name => Path.Combine (root, name)).ToArray ();
			foreach (string folder in folders) {
				if (!Directory.Exists (folder))
					throw new AddInSegmentDirectoryNotFoundException (String.Format ("The folder \"{0}\" does not exist.", folder));
			}
			return folders;
		}

		static string[][] GetSegmentFiles (string root)
		{
			return GetSegmentFolders (root).Select (GetAssemblies).ToArray ();
		}

		static string[] GetPipelineFiles (string root)
		{
			return GetSegmentFiles (root).SelectMany (list => list).ToArray ();
		}

		static string[] GetAddInFiles (string folder)
		{
			return Directory.GetDirectories (folder).SelectMany (GetAssemblies).ToArray ();
		}

		static string[] GetAssemblies (string folder)
		{
			return Directory.GetFiles (folder, "*.dll").Concat (Directory.GetFiles (folder, "*.exe")).ToArray ();
		}
	}
}
