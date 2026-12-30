//
// Copyright (C) 2026 Retiaro contributors
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//

using System;
using System.IO;
using System.Reflection;

namespace Microsoft.Compiler.VisualBasic
{
	// The Visual Basic compiler is installed next to mscorlib.dll, a directory the
	// runtime does not search by itself.
	static class RoslynLoader
	{
		static readonly string directory = FindDirectory ();

		static readonly string[] names = {
			"Microsoft.CodeAnalysis",
			"Microsoft.CodeAnalysis.VisualBasic",
			"System.Collections.Immutable",
			"System.Memory",
			"System.Reflection.Metadata",
			"System.Runtime.CompilerServices.Unsafe",
			"System.Threading.Tasks.Extensions",
		};

		static string FindDirectory ()
		{
			string installed = Path.GetDirectoryName (typeof (object).Assembly.Location);
			if (File.Exists (Path.Combine (installed, "Microsoft.CodeAnalysis.VisualBasic.dll")))
				return installed;
			// running from the source tree
			return Path.GetFullPath (Path.Combine (installed, "..", "..", "..", "..", "..", "external", "roslyn-binaries", "Microsoft.Net.Compilers", "3.9.0"));
		}

		internal static void Register ()
		{
			AppDomain.CurrentDomain.AssemblyResolve += Resolve;
		}

		static Assembly Resolve (object sender, ResolveEventArgs args)
		{
			var name = new AssemblyName (args.Name);
			if (Array.IndexOf (names, name.Name) < 0)
				return null;

			string file = Path.Combine (directory, name.Name + ".dll");
			if (!File.Exists (file))
				return null;

			// do not answer for another version that the program itself is looking for
			AssemblyName found = AssemblyName.GetAssemblyName (file);
			if (name.Version != null && name.Version > found.Version)
				return null;

			return Assembly.LoadFrom (file);
		}
	}
}
