//
// AddInProcess.cs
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
using System.Reflection;

static class AddInProcessProgram
{
	static int Main (string[] args)
	{
		int parent;
		if (args.Length != 2 || !Int32.TryParse (args [1], out parent)) {
			Console.Error.WriteLine ("This program is started by System.AddIn to run add-ins.");
			return 1;
		}
		Type server = typeof (AddInProcess).Assembly.GetType ("System.AddIn.Hosting.AddInProcessServer", true);
		server.GetMethod ("Run", BindingFlags.Public | BindingFlags.Static).Invoke (null, new object[] { args [0], parent });
		return 0;
	}
}
