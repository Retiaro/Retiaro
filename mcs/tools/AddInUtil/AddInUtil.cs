//
// AddInUtil.cs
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
using System.AddIn.Hosting;

static class AddInUtil
{
	const string PipelineRoot = "-PipelineRoot:";
	const string AddInRoot = "-AddInRoot:";

	static int Main (string[] args)
	{
		string pipelineRoot = "";
		string addInRoot = "";
		bool rebuild = false;
		bool silent = false;

		foreach (string arg in args) {
			if (arg == "-?" || arg == "/?") {
				Console.WriteLine ("AddInUtil [-PipelineRoot:<path>] [-AddInRoot:<path>] [-Rebuild] [-Silent]");
				Console.WriteLine ();
				Console.WriteLine ("Updates the add-in cache files of a folder.");
				Console.WriteLine ("  -PipelineRoot:<path>  Folder that contains the folders of the pipeline segments.");
				Console.WriteLine ("  -AddInRoot:<path>     Folder that contains one folder for each add-in.");
				Console.WriteLine ("  -Rebuild              Writes the cache files again even if they are up to date.");
				Console.WriteLine ("  -Silent               Does not show the warnings.");
				return 4;
			}
			if (arg.StartsWith (PipelineRoot, StringComparison.OrdinalIgnoreCase))
				pipelineRoot = arg.Substring (PipelineRoot.Length);
			else if (arg.StartsWith (AddInRoot, StringComparison.OrdinalIgnoreCase))
				addInRoot = arg.Substring (AddInRoot.Length);
			else if (arg.Equals ("-Rebuild", StringComparison.OrdinalIgnoreCase))
				rebuild = true;
			else if (arg.Equals ("-Silent", StringComparison.OrdinalIgnoreCase))
				silent = true;
			else
				return Fail (3, "Unknown parameter \"" + arg + "\". Use -? for help.");
		}
		if (pipelineRoot.Length == 0 && addInRoot.Length == 0)
			return Fail (2, "Specify the PipelineRoot or the AddInRoot. Use -? for help.");
		if (pipelineRoot.Length > 0 && addInRoot.Length > 0)
			return Fail (6, "Specify the PipelineRoot or the AddInRoot, not both. Use -? for help.");

		string[] warnings;
		try {
			if (pipelineRoot.Length > 0)
				warnings = rebuild ? AddInStore.Rebuild (pipelineRoot) : AddInStore.Update (pipelineRoot);
			else
				warnings = rebuild ? AddInStore.RebuildAddIns (addInRoot) : AddInStore.UpdateAddIns (addInRoot);
		} catch (Exception e) {
			return Fail (1, e.Message);
		}
		if (!silent) {
			foreach (string warning in warnings)
				Console.WriteLine ("Warning: " + warning);
		}
		Console.WriteLine ("The cache is up to date.");
		return 0;
	}

	static int Fail (int code, string message)
	{
		Console.Error.WriteLine ("Error: " + message);
		return code;
	}
}
