//
// AddInStoreTest.cs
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
using System.AddIn.Contract;
using System.AddIn.Hosting;
using System.AddIn.Pipeline;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

using Microsoft.CSharp;
using NUnit.Framework;

namespace MonoTests.System.AddIn.Hosting
{
	public abstract class CalculatorHostView
	{
		public abstract double Calculate (double a, double b);
		public abstract string DomainName { get; }
		public abstract int ProcessId { get; }
	}

	[TestFixture]
	public class AddInStoreTest
	{
		const string contractSource = @"
			using System.AddIn.Contract; using System.AddIn.Pipeline;
			[AddInContract] public interface ICalculatorContract : IContract { double Calculate (double a, double b); string GetDomainName (); int GetProcessId (); }";
		const string viewSource = @"
			using System.AddIn.Pipeline;
			[AddInBase] public abstract class CalculatorView { public abstract double Calculate (double a, double b); }";
		const string addInAdapterSource = @"
			using System; using System.AddIn.Pipeline;
			[AddInAdapter] class ViewToContract : ContractBase, ICalculatorContract {
				CalculatorView view; public ViewToContract (CalculatorView view) { this.view = view; }
				public double Calculate (double a, double b) { return view.Calculate (a, b); }
				public string GetDomainName () { return AppDomain.CurrentDomain.FriendlyName; }
				public int GetProcessId () { return System.Diagnostics.Process.GetCurrentProcess ().Id; } }";
		const string hostAdapterSource = @"
			using System.AddIn.Pipeline; using MonoTests.System.AddIn.Hosting;
			[HostAdapter] class ContractToView : CalculatorHostView {
				ICalculatorContract contract; ContractHandle handle;
				public ContractToView (ICalculatorContract contract) { this.contract = contract; handle = new ContractHandle (contract); }
				public override double Calculate (double a, double b) { return contract.Calculate (a, b); }
				public override string DomainName { get { return contract.GetDomainName (); } }
				public override int ProcessId { get { return contract.GetProcessId (); } }
				public void Release () { handle.Dispose (); } }";
		const string addInSource = @"
			using System.AddIn; using System.AddIn.Pipeline;
			[AddIn (""Sum"", Version = ""1.2"", Publisher = ""P"", Description = ""D"")] [QualificationData (""Key"", ""Value"")]
			public class Sum : CalculatorView { public override double Calculate (double a, double b) { return a + b; } }
			[AddIn (""Hidden"")] class Hidden : CalculatorView { public override double Calculate (double a, double b) { return 0; } }";

		string root;

		[SetUp]
		public void SetUp ()
		{
			root = Path.Combine (Path.GetTempPath (), "AddInStoreTest-" + Guid.NewGuid ());
			string contract = Compile (contractSource, "Contracts", "CalculatorContract");
			string view = Compile (viewSource, "AddInViews", "CalculatorView");
			Compile (addInAdapterSource, "AddInSideAdapters", "CalculatorAddInAdapter", contract, view);
			Compile (hostAdapterSource, "HostSideAdapters", "CalculatorHostAdapter", contract, typeof (CalculatorHostView).Assembly.Location);
			Compile (addInSource, Path.Combine ("AddIns", "Sum"), "Sum", view);
		}

		[TearDown]
		public void TearDown ()
		{
			try {
				Directory.Delete (root, true);
			} catch (IOException) {
			} catch (UnauthorizedAccessException) {
			}
		}

		string Compile (string source, string folder, string name, params string[] references)
		{
			Directory.CreateDirectory (Path.Combine (root, folder));
			CompilerParameters parameters = new CompilerParameters ();
			parameters.OutputAssembly = Path.Combine (root, folder, name + ".dll");
			parameters.ReferencedAssemblies.Add ("System.dll");
			parameters.ReferencedAssemblies.Add (typeof (AddInStore).Assembly.Location);
			parameters.ReferencedAssemblies.Add (typeof (IContract).Assembly.Location);
			parameters.ReferencedAssemblies.AddRange (references);
			CompilerResults results = new CSharpCodeProvider ().CompileAssemblyFromSource (parameters, source);
			Assert.IsFalse (results.Errors.HasErrors, String.Join ("\n", results.Output.Cast<string> ().ToArray ()));
			return parameters.OutputAssembly;
		}

		AddInToken Find ()
		{
			return AddInStore.FindAddIns (typeof (CalculatorHostView), root).Single ();
		}

		static void RunWithoutTestContext (Action action)
		{
			Exception error = null;
			Thread thread;
			using (ExecutionContext.SuppressFlow ()) {
				thread = new Thread (() => {
					try {
						action ();
					} catch (Exception e) {
						error = e;
					}
				});
				thread.Start ();
			}
			thread.Join ();
			if (error != null)
				throw new AssertionException (error.ToString ());
		}

		[Test]
		public void UpdateAndFind ()
		{
			Assert.Throws<InvalidOperationException> (() => Find ());
			Assert.AreEqual (0, AddInStore.Update (root).Length);
			Assert.IsTrue (File.Exists (Path.Combine (root, "PipelineSegments.store")));
			Assert.IsTrue (File.Exists (Path.Combine (root, "AddIns", "AddIns.store")));

			AddInToken token = Find ();
			Assert.AreEqual ("Sum", token.Name);
			Assert.AreEqual ("Sum", token.AddInFullName);
			Assert.AreEqual ("1.2", token.Version);
			Assert.AreEqual ("P", token.Publisher);
			Assert.AreEqual ("D", token.Description);
			Assert.AreEqual (6, token.QualificationData.Count);
			Assert.AreEqual ("Value", token.QualificationData [AddInSegmentType.AddIn] ["Key"]);
			Assert.AreEqual (AddInSegmentType.AddIn, token.Single ().Segment);
			Assert.AreEqual (token, Find ());
			Assert.AreEqual (0, AddInStore.FindAddIns (typeof (string), root).Count);
		}

		[Test]
		public void FindAddIn ()
		{
			AddInStore.Rebuild (root);
			string file = Path.Combine (root, "AddIns", "Sum", "Sum.dll");
			Assert.AreEqual (Find (), AddInStore.FindAddIn (typeof (CalculatorHostView), root, file, "Sum").Single ());
			Assert.Throws<TypeLoadException> (() => AddInStore.FindAddIn (typeof (CalculatorHostView), root, file, "Other"));
			Assert.Throws<ArgumentException> (() => AddInStore.FindAddIn (typeof (CalculatorHostView), root, file, "Hidden"));
			Assert.Throws<FileNotFoundException> (() => AddInStore.FindAddIn (typeof (CalculatorHostView), root, file + "x", "Sum"));
		}

		[Test]
		public void InvalidStore ()
		{
			Assert.Throws<ArgumentNullException> (() => AddInStore.Update (null));
			Assert.Throws<ArgumentException> (() => AddInStore.Update (""));
			Assert.Throws<DirectoryNotFoundException> (() => AddInStore.Update (Path.Combine (root, "none")));
			File.WriteAllText (Path.Combine (root, "PipelineSegments.store"), "abc");
			Assert.Throws<InvalidOperationException> (() => Find ());
			Assert.Throws<InvalidOperationException> (() => AddInStore.Update (root));
			AddInStore.Rebuild (root);
			Assert.AreEqual ("Sum", Find ().Name);
		}

		[Test]
		public void MissingSegmentFolder ()
		{
			Directory.Delete (Path.Combine (root, "Contracts"), true);
			Assert.Throws<AddInSegmentDirectoryNotFoundException> (() => AddInStore.Update (root));
			Assert.Throws<AddInSegmentDirectoryNotFoundException> (() => Find ());
		}

		[Test]
		public void AddInFolderWithoutView ()
		{
			string folder = Path.Combine (root, "Other");
			Directory.Move (Path.Combine (root, "AddIns"), folder);
			Assert.AreEqual (0, AddInStore.Update (root).Length);
			Assert.AreEqual (0, AddInStore.UpdateAddIns (folder).Length);
			Assert.AreEqual (0, AddInStore.FindAddIns (typeof (CalculatorHostView), root).Count);
			Assert.AreEqual (1, AddInStore.FindAddIns (typeof (CalculatorHostView), root, folder).Count);
			Assert.AreEqual (0, AddInStore.RebuildAddIns (folder).Length);
			Assert.AreEqual (1, AddInStore.FindAddIns (typeof (CalculatorHostView), root, folder).Count);
		}

		[Test]
		public void ViewInAddInFolder ()
		{
			File.Copy (Path.Combine (root, "AddInViews", "CalculatorView.dll"), Path.Combine (root, "AddIns", "Sum", "CalculatorView.dll"));
			Assert.AreEqual (1, AddInStore.Rebuild (root).Length);
			Assert.AreEqual (0, AddInStore.FindAddIns (typeof (CalculatorHostView), root).Count);
		}

		[Test]
		public void ActivateAndShutdown ()
		{
			RunWithoutTestContext (() => {
				AddInStore.Rebuild (root);
				AddInToken token = Find ();
				CalculatorHostView view = token.Activate<CalculatorHostView> (AddInSecurityLevel.FullTrust);
				Assert.AreEqual (3, view.Calculate (1, 2));
				Assert.AreEqual ("Sum", view.DomainName);

				AddInController controller = AddInController.GetAddInController (view);
				Assert.AreEqual (token, controller.Token);
				Assert.AreEqual ("Sum", controller.AppDomain.FriendlyName);
				Assert.IsTrue (controller.AddInEnvironment.Process.IsCurrentProcess);
				controller.Shutdown ();
				Assert.Throws<AppDomainUnloadedException> (() => view.Calculate (1, 2));
				Assert.Throws<InvalidOperationException> (() => controller.Shutdown ());
				Assert.Throws<ArgumentException> (() => AddInController.GetAddInController (view));
			});
		}

		[Test]
		public void ReleaseUnloadsDomain ()
		{
			RunWithoutTestContext (() => {
				AddInStore.Rebuild (root);
				AppDomain domain = ActivateAndRelease ();
				Assert.IsTrue (SpinWait.SpinUntil (() => {
					GC.Collect ();
					GC.WaitForPendingFinalizers ();
					return IsUnloaded (domain);
				}, 10000));
			});
		}

		[MethodImpl (MethodImplOptions.NoInlining)]
		AppDomain ActivateAndRelease ()
		{
			CalculatorHostView view = Find ().Activate<CalculatorHostView> (AddInSecurityLevel.FullTrust);
			AppDomain domain = AddInController.GetAddInController (view).AppDomain;
			view.GetType ().GetMethod ("Release").Invoke (view, null);
			return domain;
		}

		static bool IsUnloaded (AppDomain domain)
		{
			try {
				return domain.FriendlyName == null;
			} catch (AppDomainUnloadedException) {
				return true;
			}
		}

		[Test]
		public void ActivateInDomain ()
		{
			RunWithoutTestContext (() => {
				AddInStore.Rebuild (root);
				CalculatorHostView view = Find ().Activate<CalculatorHostView> (AppDomain.CurrentDomain);
				Assert.AreEqual (3, view.Calculate (1, 2));
				Assert.AreEqual (AppDomain.CurrentDomain.FriendlyName, view.DomainName);
				using (ContractHandle handle = ContractAdapter.ViewToContractAdapter (view)) {
					CalculatorHostView other = ContractAdapter.ContractToViewAdapter<CalculatorHostView> (handle, root);
					Assert.AreEqual (5, other.Calculate (2, 3));
				}
			});
		}

		[Test]
		public void ActivateInProcess ()
		{
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				Assert.Ignore ("Needs AddInProcess.exe.");
			RunWithoutTestContext (() => {
				AddInStore.Rebuild (root);
				AddInProcess process = new AddInProcess ();
				CalculatorHostView view = Find ().Activate<CalculatorHostView> (process, AddInSecurityLevel.FullTrust);
				Assert.AreEqual (3, view.Calculate (1, 2));
				Assert.AreNotEqual (global::System.Diagnostics.Process.GetCurrentProcess ().Id, view.ProcessId);
				Assert.AreEqual (process.ProcessId, view.ProcessId);
				Assert.IsTrue (process.Shutdown ());
				Assert.AreEqual (-1, process.ProcessId);
			});
		}
	}
}
