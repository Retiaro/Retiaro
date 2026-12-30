//
// AddInController.cs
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

using System.AddIn.Contract;
using System.Runtime.CompilerServices;

namespace System.AddIn.Hosting
{
	public sealed class AddInController
	{
		static readonly ConditionalWeakTable<object, AddInController> controllers = new ConditionalWeakTable<object, AddInController> ();

		readonly AddInToken token;
		readonly AddInEnvironment environment;
		readonly bool ownsDomain;
		IContract contract;
		bool closed;

		internal AddInController (AddInToken token, AddInEnvironment environment, IContract contract, bool ownsDomain)
		{
			this.token = token;
			this.environment = environment;
			this.contract = contract;
			this.ownsDomain = ownsDomain;
		}

		internal static void Register (object view, AddInController controller)
		{
			controllers.Add (view, controller);
		}

		internal static AddInController Find (object view)
		{
			AddInController controller;
			return controllers.TryGetValue (view, out controller) && !controller.closed ? controller : null;
		}

		internal IContract GetContract (object view)
		{
			lock (this) {
				if (contract == null)
					contract = AddInActivator.Adapt (token, view);
				return contract;
			}
		}

		public AppDomain AppDomain {
			get {
				CheckOpen ();
				return environment.Domain;
			}
		}

		public AddInToken Token {
			get { return token; }
		}

		public AddInEnvironment AddInEnvironment {
			get {
				CheckOpen ();
				return environment;
			}
		}

		void CheckOpen ()
		{
			if (closed)
				throw new ObjectDisposedException (typeof (AddInController).FullName);
		}

		public static AddInController GetAddInController (object addIn)
		{
			if (addIn == null)
				throw new ArgumentNullException ("addIn");
			AddInController controller = Find (addIn);
			if (controller == null)
				throw new ArgumentException ("The object is not an activated add-in.");
			return controller;
		}

		public void Shutdown ()
		{
			lock (this) {
				if (closed)
					throw new InvalidOperationException ("The add-in is already shut down.");
				closed = true;
			}
			contract = null;
			if (ownsDomain)
				environment.Unload ();
		}
	}
}
