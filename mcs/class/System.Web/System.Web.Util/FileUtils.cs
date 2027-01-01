//
// System.Web.Compilation.AppCodeCompiler: A compiler for the App_Code folder
//
// Authors:
//   Marek Habersack (grendello@gmail.com)
//
// (C) 2006 Marek Habersack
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
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Configuration;

namespace System.Web.Util
{
	internal sealed class FileUtils
	{
		internal delegate object CreateTempFile (string path);

		const int ERROR_FILE_NOT_FOUND = 2;
		const int ERROR_PATH_NOT_FOUND = 3;
		const int ERROR_INVALID_NAME = 123;

		static Random rnd = new Random ();

		[DllImport ("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
		static extern int GetLongPathNameW (string path, StringBuilder longPath, int size);

		internal static bool MayHaveOtherName (string path)
		{
			for (int i = 0; i < path.Length; i++) {
				char c = path [i];
				if (c == '~')
					return true;
				if ((c == '.' || Char.IsWhiteSpace (c)) && (i + 1 == path.Length || path [i + 1] == '/' || path [i + 1] == '\\'))
					return true;
			}
			return false;
		}

		internal static bool EndsWithFileSystemSpace (string path)
		{
			char last = path.Length == 0 ? '\0' : path [path.Length - 1];
			return last == ' ' || last == '\u0085' || last == '\u00a0';
		}

		internal static bool RelaxedMapping {
			get {
				HttpRuntimeSection section = HttpRuntime.Section;
				return section != null && section.RelaxedUrlToFileSystemMapping;
			}
		}

		internal static void CheckVirtualPath (string virtualPath, string physicalPath)
		{
			if (!RuntimeHelpers.RunningOnWindows || !MayHaveOtherName (virtualPath))
				return;

			string path = WebConfigurationHost.GetPathInApplication (virtualPath);
			if (!RelaxedMapping && (path + "/").Contains ("./") || HasOtherName (virtualPath, physicalPath))
				throw PathNotFound (virtualPath);
		}

		internal static bool IsOtherName (string virtualPath, string physicalPath)
		{
			try {
				return HasOtherName (virtualPath, physicalPath);
			} catch (ArgumentException) {
				return true;
			}
		}

		static bool HasOtherName (string virtualPath, string physicalPath)
		{
			if (!RuntimeHelpers.RunningOnWindows || !MayHaveOtherName (virtualPath))
				return false;

			string path = WebConfigurationHost.GetPathInApplication (virtualPath);
			if (path.Length == 0)
				return false;

			string [] names = path.Split ('/');
			string root = HttpRuntime.AppDomainAppPath.TrimEnd (Path.DirectorySeparatorChar);
			if (HasOtherName (root, names, 0))
				return true;
			if (physicalPath == null)
				return false;

			string directory = physicalPath.TrimEnd (Path.DirectorySeparatorChar);
			int first = names.Length;
			while (first > 0 && directory.EndsWith (Path.DirectorySeparatorChar + names [first - 1], StringComparison.OrdinalIgnoreCase))
				directory = directory.Substring (0, directory.Length - names [--first].Length - 1);
			return !String.Equals (directory, root, StringComparison.OrdinalIgnoreCase) && HasOtherName (directory, names, first);
		}

		internal static HttpException PathNotFound (string virtualPath)
		{
			return new HttpException (404, "Path '" + virtualPath + "' was not found.", virtualPath);
		}

		static bool HasOtherName (string directory, string [] names, int first)
		{
			for (int i = first; i < names.Length; i++) {
				string parent = directory;
				directory += Path.DirectorySeparatorChar + names [i];
				if (!MayHaveOtherName (names [i]))
					continue;
				string name;
				try {
					name = GetLongName (directory);
				} catch (ArgumentException) {
					if (Directory.Exists (parent))
						throw;
					return false;
				}
				if (name == null)
					return false;
				if (!String.Equals (name, names [i], StringComparison.OrdinalIgnoreCase))
					return true;
			}
			return false;
		}

		static string GetLongName (string path)
		{
			path = Path.GetFullPath (path);
			var buffer = new StringBuilder (260);
			int length = GetLongPathNameW (path, buffer, buffer.Capacity);
			if (length > buffer.Capacity) {
				buffer = new StringBuilder (length);
				length = GetLongPathNameW (path, buffer, buffer.Capacity);
			}
			if (length == 0) {
				int error = Marshal.GetLastWin32Error ();
				return error == ERROR_FILE_NOT_FOUND || error == ERROR_PATH_NOT_FOUND || error == ERROR_INVALID_NAME ? null : String.Empty;
			}
			return Path.GetFileName (buffer.ToString ());
		}
		
		internal static object CreateTemporaryFile (string tempdir, CreateTempFile createFile)
		{
			return CreateTemporaryFile (tempdir, null, null, createFile);
		}

		internal static object CreateTemporaryFile (string tempdir, string extension, CreateTempFile createFile)
		{
			return CreateTemporaryFile (tempdir, null, extension, createFile);
		}

		internal static object CreateTemporaryFile (string tempdir, string prefix, string extension, CreateTempFile createFile)
		{
			if (tempdir == null || tempdir.Length == 0)
				return null;
			if (createFile == null)
				return null;
			string path = null;
			object ret = null;
			int num;
			
			do {
				lock (rnd) {
					num = rnd.Next ();
				}

                                path = Path.Combine (tempdir,
						     String.Format ("{0}{1}{2}", (prefix != null) ? prefix + "." : "",
								    num.ToString ("x", Helpers.InvariantCulture),
								    (extension != null) ? "." + extension : ""));
                                        
                                try {
                                        ret = createFile (path);
                                } catch (System.IO.IOException) {
                                } catch { throw; }
                        } while (ret == null);

			return ret;
		}

		[Conditional ("DEVEL")]
		public static void WriteLineLog (string logFilePath, string format, params object[] parms)
		{
			WriteLog (logFilePath, format + Environment.NewLine, parms);
		}
		
		[Conditional ("DEVEL")]
		public static void WriteLog (string logFilePath, string format, params object[] parms)
		{
			string path = logFilePath != null && logFilePath.Length > 0 ? logFilePath :
				Path.Combine (Path.GetTempPath (), "System.Web.log");
			using (TextWriter tw = new StreamWriter (path, true)) {
				if (parms != null && parms.Length > 0)
					tw.Write (format, parms);
				else
					tw.Write (format);
			}
		}
	}
}
