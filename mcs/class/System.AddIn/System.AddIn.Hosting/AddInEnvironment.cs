//
// AddInEnvironment.cs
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
	public sealed class AddInEnvironment
	{
		readonly AddInProcess process;
		readonly AppDomain domain;
		AddInDomainServer server;

		public AddInEnvironment (AppDomain appDomain)
		{
			if (appDomain == null)
				throw new ArgumentNullException ("appDomain");
			domain = appDomain;
			process = AddInProcess.Current;
		}

		internal AddInEnvironment (AddInProcess process, AddInDomainServer server)
		{
			this.process = process;
			this.server = server;
			if (process.IsCurrentProcess)
				domain = server.Domain;
		}

		public AddInProcess Process {
			get { return process; }
		}

		internal bool IsCurrentDomain {
			get { return domain == AppDomain.CurrentDomain; }
		}

		internal AppDomain Domain {
			get { return domain; }
		}

		internal AddInDomainServer Server {
			get {
				if (server == null)
					server = AddInDomainServer.Create (domain);
				return server;
			}
		}

		internal void Unload ()
		{
			try {
				process.Unload (Server);
			} catch (Exception e) when (AddInChannel.IsClosed (e)) {
			}
		}
	}
}
