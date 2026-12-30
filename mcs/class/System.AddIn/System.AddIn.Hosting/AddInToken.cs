//
// AddInToken.cs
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
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Security;

namespace System.AddIn.Hosting
{
	[Serializable]
	public sealed class AddInToken : IEnumerable<QualificationDataItem>
	{
		readonly string root;
		readonly PipelineType hostView;
		readonly PipelineSegment hostAdapter;
		readonly PipelineSegment contract;
		readonly PipelineSegment addInAdapter;
		readonly PipelineSegment addInView;
		readonly PipelineSegment addIn;

		internal AddInToken (string root, PipelineType hostView, PipelineSegment hostAdapter, PipelineSegment contract, PipelineSegment addInAdapter, PipelineSegment addInView, PipelineSegment addIn)
		{
			this.root = root;
			this.hostView = hostView;
			this.hostAdapter = hostAdapter;
			this.contract = contract;
			this.addInAdapter = addInAdapter;
			this.addInView = addInView;
			this.addIn = addIn;
		}

		public static bool EnableDirectConnect { get; set; }

		internal PipelineType HostView {
			get { return hostView; }
		}

		internal PipelineSegment HostAdapter {
			get { return hostAdapter; }
		}

		internal PipelineSegment Contract {
			get { return contract; }
		}

		internal PipelineSegment AddInAdapter {
			get { return addInAdapter; }
		}

		internal PipelineSegment AddInView {
			get { return addInView; }
		}

		internal PipelineSegment AddIn {
			get { return addIn; }
		}

		public string AddInFullName {
			get { return addIn.Type.FullName; }
		}

		public string Name {
			get { return addIn.Name; }
		}

		public string Publisher {
			get { return addIn.Publisher; }
		}

		public string Version {
			get { return addIn.Version; }
		}

		public string Description {
			get { return addIn.Description; }
		}

		public AssemblyName AssemblyName {
			get { return new AssemblyName (addIn.Type.AssemblyName); }
		}

		public IDictionary<AddInSegmentType, IDictionary<string, string>> QualificationData {
			get {
				Dictionary<AddInSegmentType, IDictionary<string, string>> data = new Dictionary<AddInSegmentType, IDictionary<string, string>> ();
				data.Add (AddInSegmentType.HostViewOfAddIn, new ReadOnlyDictionary<string, string> (new Dictionary<string, string> ()));
				foreach (PipelineSegment segment in Segments) {
					Dictionary<string, string> items = new Dictionary<string, string> ();
					foreach (KeyValuePair<string, string> item in segment.QualificationData)
						items [item.Key] = item.Value;
					data.Add (segment.Kind, new ReadOnlyDictionary<string, string> (items));
				}
				return new ReadOnlyDictionary<AddInSegmentType, IDictionary<string, string>> (data);
			}
		}

		PipelineSegment[] Segments {
			get { return new[] { hostAdapter, contract, addInAdapter, addInView, addIn }; }
		}

		public T Activate<T> (AddInSecurityLevel trustLevel)
		{
			return Activate<T> (trustLevel, Name);
		}

		public T Activate<T> (AddInSecurityLevel trustLevel, string appDomainName)
		{
			if (appDomainName == null)
				throw new ArgumentNullException ("appDomainName");
			return Activate<T> (AddInProcess.Current, AddInActivator.GetPermissions (trustLevel), appDomainName);
		}

		public T Activate<T> (PermissionSet permissions)
		{
			if (permissions == null)
				throw new ArgumentNullException ("permissions");
			return Activate<T> (AddInProcess.Current, permissions, Name);
		}

		public T Activate<T> (AddInProcess process, AddInSecurityLevel level)
		{
			return Activate<T> (process, AddInActivator.GetPermissions (level), Name);
		}

		public T Activate<T> (AddInProcess process, PermissionSet permissionSet)
		{
			return Activate<T> (process, permissionSet, Name);
		}

		public T Activate<T> (AppDomain target)
		{
			if (target == null)
				throw new ArgumentNullException ("target");
			return Activate<T> (new AddInEnvironment (target));
		}

		public T Activate<T> (AddInEnvironment environment)
		{
			if (environment == null)
				throw new ArgumentNullException ("environment");
			return AddInActivator.Activate<T> (this, environment, false);
		}

		T Activate<T> (AddInProcess process, PermissionSet permissions, string name)
		{
			if (process == null)
				throw new ArgumentNullException ("process");
			if (permissions == null)
				throw new ArgumentNullException ("permissionSet");
			AddInEnvironment environment = process.CreateEnvironment (name, addIn.Type.Location, permissions);
			try {
				return AddInActivator.Activate<T> (this, environment, true);
			} catch {
				environment.Unload ();
				throw;
			}
		}

		public IEnumerator<QualificationDataItem> GetEnumerator ()
		{
			return Segments.SelectMany (segment => segment.QualificationData, (segment, item) => new QualificationDataItem (segment.Kind, item.Key, item.Value)).GetEnumerator ();
		}

		IEnumerator IEnumerable.GetEnumerator ()
		{
			return GetEnumerator ();
		}

		public override bool Equals (object obj)
		{
			AddInToken other = obj as AddInToken;
			return other != null && root == other.root && hostView.IsSame (other.hostView)
				&& Segments.Zip (other.Segments, (x, y) => x.IsSame (y)).All (same => same);
		}

		public override int GetHashCode ()
		{
			return addIn.Type.AssemblyQualifiedName.GetHashCode () ^ hostAdapter.Type.AssemblyQualifiedName.GetHashCode ();
		}

		public override string ToString ()
		{
			return Name;
		}
	}
}
