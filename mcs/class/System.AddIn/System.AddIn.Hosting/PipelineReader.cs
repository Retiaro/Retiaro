//
// PipelineReader.cs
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
using System.AddIn.Pipeline;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace System.AddIn.Hosting
{
	sealed class PipelineReader : MarshalByRefObject
	{
		readonly Dictionary<string, List<string>> files = new Dictionary<string, List<string>> (StringComparer.OrdinalIgnoreCase);
		readonly List<string> warnings = new List<string> ();
		bool isIncomplete;

		readonly Dictionary<string, string> loaded = new Dictionary<string, string> ();

		public static PipelineSegment[] Read (AddInSegmentType[] kinds, string[][] assemblies, string[] references, List<string> warnings, out bool isIncomplete)
		{
			bool incomplete = false;
			PipelineSegment[] result = Run (reader => {
				PipelineSegment[] segments = reader.ReadAll (kinds, assemblies, references);
				warnings.AddRange (reader.GetWarnings ());
				incomplete = reader.GetIncomplete ();
				return segments;
			});
			isIncomplete = incomplete;
			return result;
		}

		public static PipelineSegment ReadAddIn (string file, string typeName, string[] references)
		{
			return Run (reader => reader.ReadOne (file, typeName, references));
		}

		static T Run<T> (Func<PipelineReader, T> read)
		{
			AppDomainSetup setup = new AppDomainSetup ();
			setup.ApplicationBase = AppDomain.CurrentDomain.BaseDirectory;
			AppDomain domain = AppDomain.CreateDomain ("AddInStore", null, setup);
			try {
				PipelineReader reader = (PipelineReader) domain.CreateInstanceAndUnwrap (typeof (PipelineReader).Assembly.FullName, typeof (PipelineReader).FullName);
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies ().Where (a => !a.IsDynamic && !a.GlobalAssemblyCache && !String.IsNullOrEmpty (a.Location)).ToArray ();
				reader.UseLoaded (assemblies.Select (a => a.FullName).ToArray (), assemblies.Select (a => a.Location).ToArray ());
				return read (reader);
			} finally {
				AppDomain.Unload (domain);
			}
		}

		void UseLoaded (string[] names, string[] locations)
		{
			for (int i = 0; i < names.Length; i++)
				loaded [names [i]] = locations [i];
		}

		bool GetIncomplete ()
		{
			return isIncomplete;
		}

		string[] GetWarnings ()
		{
			return warnings.ToArray ();
		}

		PipelineSegment[] ReadAll (AddInSegmentType[] kinds, string[][] assemblies, string[] references)
		{
			Use (assemblies.SelectMany (list => list).Concat (references));
			List<PipelineSegment> segments = new List<PipelineSegment> ();
			for (int i = 0; i < kinds.Length; i++) {
				if (kinds [i] != AddInSegmentType.AddIn) {
					foreach (string file in assemblies [i])
						ReadAssembly (kinds [i], file, segments);
				} else {
					foreach (var folder in assemblies [i].GroupBy (file => Path.GetDirectoryName (file)))
						ReadAddInFolder (folder, segments);
				}
			}
			return segments.ToArray ();
		}

		PipelineSegment ReadOne (string file, string typeName, string[] references)
		{
			Use (references);
			Type type = Assembly.ReflectionOnlyLoadFrom (file).GetType (typeName, false);
			if (type == null)
				throw new TypeLoadException (String.Format ("The type \"{0}\" is not in the assembly \"{1}\".", typeName, file));
			PipelineSegment segment = ReadType (AddInSegmentType.AddIn, type, file);
			if (segment == null)
				throw new ArgumentException (String.Format ("The type \"{0}\" of the assembly \"{1}\" is not an add-in.", typeName, file));
			return segment;
		}

		void Use (IEnumerable<string> assemblies)
		{
			foreach (string file in assemblies) {
				string name = Path.GetFileNameWithoutExtension (file);
				List<string> list;
				if (!files.TryGetValue (name, out list))
					files.Add (name, list = new List<string> ());
				list.Add (file);
			}
			AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve += Resolve;
		}

		Assembly Resolve (object sender, ResolveEventArgs args)
		{
			AssemblyName name = new AssemblyName (args.Name);
			List<string> list;
			if (files.TryGetValue (name.Name, out list)) {
				string requesting = args.RequestingAssembly == null ? null : Path.GetDirectoryName (args.RequestingAssembly.Location);
				foreach (string file in list.OrderBy (f => Path.GetDirectoryName (f) == requesting ? 0 : 1)) {
					try {
						if (AssemblyName.GetAssemblyName (file).FullName == name.FullName)
							return Assembly.ReflectionOnlyLoadFrom (file);
					} catch (IOException) {
					} catch (BadImageFormatException) {
					}
				}
			}
			try {
				return Assembly.ReflectionOnlyLoad (AppDomain.CurrentDomain.ApplyPolicy (args.Name));
			} catch (IOException) {
				string location;
				return loaded.TryGetValue (args.Name, out location) ? Assembly.ReflectionOnlyLoadFrom (location) : null;
			}
		}

		void ReadAddInFolder (IEnumerable<string> assemblies, List<PipelineSegment> segments)
		{
			List<PipelineSegment> found = new List<PipelineSegment> ();
			List<PipelineSegment> views = new List<PipelineSegment> ();
			foreach (string file in assemblies) {
				if (ReadAssembly (AddInSegmentType.AddIn, file, found))
					ReadSegments (AddInSegmentType.AddInView, file, views);
			}
			foreach (string file in views.Select (view => view.Type.Location).Distinct ())
				warnings.Add (String.Format ("The assembly \"{0}\" contains an add-in view and must not be in the folder of an add-in. The add-ins of this folder are ignored.", file));
			if (views.Count == 0)
				segments.AddRange (found);
		}

		bool ReadAssembly (AddInSegmentType kind, string file, List<PipelineSegment> segments)
		{
			int count = segments.Count;
			if (!ReadSegments (kind, file, segments))
				return false;
			if (segments.Count == count && kind != AddInSegmentType.AddIn)
				warnings.Add (String.Format ("The assembly \"{0}\" does not contain a pipeline segment of kind {1}.", file, kind));
			return true;
		}

		bool ReadSegments (AddInSegmentType kind, string file, List<PipelineSegment> segments)
		{
			try {
				foreach (Type type in Assembly.ReflectionOnlyLoadFrom (file).GetTypes ()) {
					PipelineSegment segment = ReadType (kind, type, file);
					if (segment != null)
						segments.Add (segment);
				}
				return true;
			} catch (ReflectionTypeLoadException) when (kind == AddInSegmentType.AddIn || kind == AddInSegmentType.HostSideAdapter) {
				isIncomplete = true;
			} catch (ReflectionTypeLoadException e) {
				warnings.Add (String.Format ("The types of the assembly \"{0}\" cannot be loaded. {1}", file, e.LoaderExceptions.Length > 0 ? e.LoaderExceptions [0].Message : e.Message));
			} catch (Exception e) {
				warnings.Add (String.Format ("The assembly \"{0}\" cannot be loaded. {1}", file, e.Message));
			}
			return false;
		}

		PipelineSegment ReadType (AddInSegmentType kind, Type type, string file)
		{
			IList<CustomAttributeData> attributes = CustomAttributeData.GetCustomAttributes (type);
			CustomAttributeData marker = Find (attributes, GetMarker (kind));
			if (marker == null)
				return null;

			PipelineSegment segment = new PipelineSegment ();
			segment.Kind = kind;
			segment.Type = new PipelineType (type.Assembly.FullName, type.FullName, file);
			segment.Bases = GetBases (type);
			segment.Accepts = new PipelineType [0];
			segment.QualificationData = attributes.Where (a => IsNamed (a, typeof (QualificationDataAttribute)))
				.Select (a => new KeyValuePair<string, string> ((string) a.ConstructorArguments [0].Value, (string) a.ConstructorArguments [1].Value)).ToArray ();

			string problem = null;
			switch (kind) {
			case AddInSegmentType.Contract:
				if (!segment.IsBasedOn (new PipelineType (typeof (IContract))))
					problem = "it does not implement IContract";
				break;
			case AddInSegmentType.HostSideAdapter:
			case AddInSegmentType.AddInSideAdapter:
				segment.Accepts = type.GetConstructors (BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
					.Select (c => c.GetParameters ()).Where (p => p.Length == 1).Select (p => new PipelineType (p [0].ParameterType)).ToArray ();
				if (segment.Accepts.Length == 0)
					problem = "it has no constructor with one parameter";
				break;
			case AddInSegmentType.AddInView:
				object views = GetNamedArgument (marker, "ActivatableAs");
				if (views != null)
					segment.Accepts = ((IEnumerable<CustomAttributeTypedArgument>) views).Select (a => new PipelineType ((Type) a.Value)).ToArray ();
				break;
			case AddInSegmentType.AddIn:
				segment.Name = (string) marker.ConstructorArguments [0].Value;
				segment.Publisher = (string) GetNamedArgument (marker, "Publisher");
				segment.Version = (string) GetNamedArgument (marker, "Version");
				segment.Description = (string) GetNamedArgument (marker, "Description");
				if (!type.IsVisible)
					return null;
				if (String.IsNullOrEmpty (segment.Name))
					problem = "its AddInAttribute has no name";
				else if (!type.IsAbstract && type.GetConstructor (Type.EmptyTypes) == null)
					problem = "it has no public constructor without parameters";
				break;
			}
			if (problem == null)
				return segment;
			warnings.Add (String.Format ("The type \"{0}\" of the assembly \"{1}\" is ignored: {2}.", type.FullName, file, problem));
			return null;
		}

		static PipelineType[] GetBases (Type type)
		{
			List<PipelineType> bases = new List<PipelineType> ();
			for (Type parent = type.BaseType; parent != null && (parent.BaseType != null || parent == type.BaseType); parent = parent.BaseType)
				bases.Add (new PipelineType (parent));
			foreach (Type parent in type.GetInterfaces ())
				bases.Add (new PipelineType (parent));
			return bases.ToArray ();
		}

		static Type GetMarker (AddInSegmentType kind)
		{
			switch (kind) {
			case AddInSegmentType.HostSideAdapter: return typeof (HostAdapterAttribute);
			case AddInSegmentType.Contract: return typeof (AddInContractAttribute);
			case AddInSegmentType.AddInSideAdapter: return typeof (AddInAdapterAttribute);
			case AddInSegmentType.AddInView: return typeof (AddInBaseAttribute);
			default: return typeof (AddInAttribute);
			}
		}

		static bool IsNamed (CustomAttributeData data, Type type)
		{
			return data.Constructor.DeclaringType.FullName == type.FullName;
		}

		static CustomAttributeData Find (IList<CustomAttributeData> attributes, Type type)
		{
			return attributes.FirstOrDefault (a => IsNamed (a, type));
		}

		static object GetNamedArgument (CustomAttributeData data, string name)
		{
			return data.NamedArguments.Where (a => a.MemberInfo.Name == name).Select (a => a.TypedValue.Value).FirstOrDefault ();
		}
	}
}
