//
// System.IO.DefaultWatcher.cs: default IFileWatcher
//
// Authors:
//	Gonzalo Paniagua Javier (gonzalo@ximian.com)
//
// (c) 2004 Novell, Inc. (http://www.novell.com)
//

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
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace System.IO {
	class DefaultWatcherData {
		public FileSystemWatcher FSW;
		public string Directory;
		public string FileMask;
		public bool IncludeSubdirs;
		public bool Enabled;
		public DateTime DisabledTime;

		public object FilesLock = new object ();
		public Dictionary<string, FileData> Files;
		public int Scan; // Number of the current pass over the directories.
	}

	class FileData {
		public string Directory;
		public FileAttributes Attributes;
		public bool NotExists;
		public int Scan; // Last pass that looked at Directory.
		public DateTime CreationTime;
		public DateTime LastWriteTime;
	}

	class DefaultWatcher : IFileWatcher
	{
		static DefaultWatcher instance;
		static Thread thread;
		static Hashtable watches;

		private DefaultWatcher ()
		{
		}

		// Locked by caller
		public static bool GetInstance (out IFileWatcher watcher)
		{
			if (instance != null) {
				watcher = instance;
				return true;
			}

			instance = new DefaultWatcher ();
			watcher = instance;
			return true;
		}

		public void StartDispatching (object handle)
		{
			var fsw = handle as FileSystemWatcher;
			DefaultWatcherData data;
			lock (this) {
				if (watches == null)
					watches = new Hashtable ();

				if (thread == null) {
					thread = new Thread (new ThreadStart (Monitor));
					thread.IsBackground = true;
					thread.Start ();
				}
			}

			lock (watches) {
				// Start afresh: the monitor thread may still be using the previous data.
				data = (DefaultWatcherData) watches [fsw];
				if (data != null)
					data.Enabled = false;

				data = new DefaultWatcherData ();
				data.Files = new Dictionary<string, FileData>();
				data.FSW = fsw;
				data.Directory = fsw.FullPath;
				data.FileMask = fsw.MangledFilter;
				data.IncludeSubdirs = fsw.IncludeSubdirectories;
				data.Enabled = true;
				data.DisabledTime = DateTime.MaxValue;
				UpdateDataAndDispatch (data, false);
				watches [fsw] = data;
			}
		}

		public void StopDispatching (object handle)
		{
			var fsw = handle as FileSystemWatcher;
			DefaultWatcherData data;
			lock (this) {
				if (watches == null) return;
			}

			lock (watches) {
				data = (DefaultWatcherData) watches [fsw];
				if (data != null) {
					lock (data.FilesLock) {
						data.Enabled = false;
						data.DisabledTime = DateTime.UtcNow;
					}
				}
			}
		}

		public void Dispose (object handle)
		{
			// does nothing
		}


		void Monitor ()
		{
			int zeroes = 0;

			while (true) {
				Thread.Sleep (750);

				Hashtable my_watches;
				lock (watches) {
					if (watches.Count == 0) {
						if (++zeroes == 20)
							break;
						continue;
					}

					my_watches = (Hashtable) watches.Clone ();
				}

				if (my_watches.Count != 0) {
					zeroes = 0;
					foreach (DefaultWatcherData data in my_watches.Values) {
						bool remove = UpdateDataAndDispatch (data, true);
						if (remove)
							lock (watches)
								if (watches [data.FSW] == data)
									watches.Remove (data.FSW);
					}
				}
			}

			lock (this) {
				thread = null;
			}
		}

		bool UpdateDataAndDispatch (DefaultWatcherData data, bool dispatch)
		{
			if (!data.Enabled) {
				return (data.DisabledTime != DateTime.MaxValue &&
					(DateTime.UtcNow - data.DisabledTime).TotalSeconds > 5);
			}

			data.Scan++;
			DoFiles (data, data.Directory, dispatch);
			return false;
		}

		static void DispatchEvents (DefaultWatcherData data, FileAction action, string filename)
		{
			if (!data.Enabled)
				return;

			FileSystemWatcher fsw = data.FSW;
			RenamedEventArgs renamed = null;

			// The events carry the name relative to the watched directory.
			filename = filename.Substring (data.Directory.Length).TrimStart (Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

			lock (fsw) {
				fsw.DispatchEvents (action, filename, ref renamed);
				if (fsw.Waiting) {
					fsw.Waiting = false;
					System.Threading.Monitor.PulseAll (fsw);
				}
			}
		}

		static string [] NoStringsArray = new string [0];
		void DoFiles (DefaultWatcherData data, string directory, bool dispatch)
		{
			string [] subdirs = NoStringsArray;
			string [] files = NoStringsArray;

			if (Directory.Exists (directory)) {
				try {
					if (data.IncludeSubdirs)
						subdirs = Directory.GetDirectories (directory);
					files = Directory.GetFileSystemEntries (directory, data.FileMask);
				} catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) {
					// Either it was just deleted, or it cannot be read: its files are then left as they were.
					if (Directory.Exists (directory)) {
						KeepFiles (data, directory);
						return;
					}
					subdirs = files = NoStringsArray;
				}
			}

			foreach (string d in subdirs)
				DoFiles (data, d, dispatch);

			if (dispatch && directory == data.Directory)
				RemoveUnvisitedFiles (data);

			lock (data.FilesLock) {
				if (data.Enabled)
					IterateAndModifyFilesData (data, directory, dispatch, files);
			}
		}

		void KeepFiles (DefaultWatcherData data, string directory)
		{
			string prefix = directory + Path.DirectorySeparatorChar;
			lock (data.FilesLock) {
				foreach (FileData fd in data.Files.Values) {
					if (fd.Directory == directory || fd.Directory.StartsWith (prefix, StringComparison.Ordinal))
						fd.Scan = data.Scan;
				}
			}
		}

		// The files of the subdirectories that no longer exist.
		void RemoveUnvisitedFiles (DefaultWatcherData data)
		{
			lock (data.FilesLock) {
				if (!data.Enabled)
					return;

				List<string> removed = null;
				foreach (var entry in data.Files) {
					FileData fd = entry.Value;
					if (fd.Scan == data.Scan || fd.Directory == data.Directory)
						continue;

					if (removed == null)
						removed = new List<string> ();

					removed.Add (entry.Key);
				}

				if (removed == null)
					return;

				foreach (string filename in removed) {
					data.Files.Remove (filename);
					DispatchEvents (data, FileAction.Removed, filename);
				}
			}
		}

		void IterateAndModifyFilesData (DefaultWatcherData data, string directory, bool dispatch, string[] files)
		{
			/* Set all as untested */
			foreach (var entry in data.Files) {
				FileData fd = entry.Value;
				if (fd.Directory == directory) {
					fd.NotExists = true;
					fd.Scan = data.Scan;
				}
			}

			/* New files */
			foreach (string filename in files) {
				if (!data.Files.TryGetValue (filename, out var fd)) {
					try {
						fd = CreateFileData (directory, filename);
						fd.Scan = data.Scan;
						data.Files.Add (filename, fd);
					} catch {
						// The file might have been removed in the meanwhile
						data.Files.Remove (filename);
						continue;
					}

					if (dispatch)
						DispatchEvents (data, FileAction.Added, filename);
				} else if (fd.Directory == directory) {
					fd.NotExists = false;
				}
			}

			if (!dispatch) // We only initialize the file list
				return;

			/* Removed files */
			List<string> removed = null;
			foreach (var entry in data.Files) {
				var filename = entry.Key;
				FileData fd = entry.Value;
				if (fd.NotExists) {
					if (removed == null)
						removed = new List<string> ();

					removed.Add (filename);
					DispatchEvents (data, FileAction.Removed, filename);
				}
			}

			if (removed != null) {
				foreach (string filename in removed)
					data.Files.Remove (filename);

				removed = null;
			}

			/* Changed files */
			foreach (var entry in data.Files) {
				var filename = entry.Key;
				FileData fd = entry.Value;
				if (fd.Directory != directory)
					continue;

				DateTime creation, write;
				try {
					creation = File.GetCreationTime (filename);
					write = File.GetLastWriteTime (filename);
				} catch {
					/* Deleted */
					if (removed == null)
						removed = new List<string> ();

					removed.Add (filename);
					DispatchEvents (data, FileAction.Removed, filename);
					continue;
				}

				if (creation != fd.CreationTime || write != fd.LastWriteTime) {
					fd.CreationTime = creation;
					fd.LastWriteTime = write;
					DispatchEvents (data, FileAction.Modified, filename);
				}
			}

			if (removed != null) {
				foreach (string filename in removed)
					data.Files.Remove (filename);
			}

		}

		static FileData CreateFileData (string directory, string filename)
		{
			FileData fd = new FileData ();
			string fullpath = Path.Combine (directory, filename);
			fd.Directory = directory;
			fd.Attributes = File.GetAttributes (fullpath);
			fd.CreationTime = File.GetCreationTime (fullpath);
			fd.LastWriteTime = File.GetLastWriteTime (fullpath);
			return fd;
		}
	}
}
