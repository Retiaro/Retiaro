//
// AddInActivator.cs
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
using System.Security;
using System.Security.Policy;

namespace System.AddIn.Hosting
{
	static class AddInActivator
	{
		public const string OwnerKey = "System.AddIn.Owner";

		static readonly HashSet<string> folders = new HashSet<string> (StringComparer.OrdinalIgnoreCase);

		public static T Activate<T> (AddInToken token, AddInEnvironment environment, bool ownsDomain)
		{
			if (AddInToken.EnableDirectConnect && !ownsDomain && environment.IsCurrentDomain && token.HostView.IsSame (token.AddInView.Type)) {
				UseFolders (token.AddIn, token.AddInAdapter, token.AddInView, token.Contract);
				object addIn = CreateAddIn (token);
				T direct = (T) addIn;
				AddInController.Register (addIn, new AddInController (token, environment, null, false));
				return direct;
			}

			IContract contract = environment.Server.Activate (token, ownsDomain);
			object view = CreateHostAdapter (contract, token.Contract, token.HostAdapter);
			T result = (T) view;
			AddInController.Register (view, new AddInController (token, environment, contract, ownsDomain));
			return result;
		}

		public static object CreateHostAdapter (IContract contract, PipelineSegment contractSegment, PipelineSegment adapter)
		{
			UseFolders (contractSegment, adapter);
			Type type = Load (contractSegment);
			return Create (Load (adapter), type, contract);
		}

		public static IContract CreateContract (AddInToken token)
		{
			UseFolders (token.AddIn, token.AddInAdapter, token.AddInView, token.Contract);
			return Adapt (token, CreateAddIn (token));
		}

		public static IContract Adapt (AddInToken token, object addIn)
		{
			Type adapter = Load (token.AddInAdapter);
			for (Type view = addIn.GetType (); view != null; view = view.BaseType) {
				if (GetConstructor (adapter, view) != null)
					return (IContract) Create (adapter, view, addIn);
			}
			foreach (Type view in addIn.GetType ().GetInterfaces ()) {
				if (GetConstructor (adapter, view) != null)
					return (IContract) Create (adapter, view, addIn);
			}
			throw new InvalidOperationException (String.Format ("The adapter \"{0}\" does not accept the add-in \"{1}\".", token.AddInAdapter.Type.FullName, token.AddInFullName));
		}

		static object CreateAddIn (AddInToken token)
		{
			return Activator.CreateInstance (Load (token.AddIn));
		}

		static ConstructorInfo GetConstructor (Type adapter, Type parameter)
		{
			foreach (ConstructorInfo constructor in adapter.GetConstructors (BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) {
				ParameterInfo[] parameters = constructor.GetParameters ();
				if (parameters.Length == 1 && parameters [0].ParameterType == parameter)
					return constructor;
			}
			return null;
		}

		static object Create (Type adapter, Type parameter, object argument)
		{
			return GetConstructor (adapter, parameter).Invoke (new[] { argument });
		}

		static void UseFolders (params PipelineSegment[] segments)
		{
			lock (folders) {
				if (folders.Count == 0)
					AppDomain.CurrentDomain.AssemblyResolve += Resolve;
				foreach (PipelineSegment segment in segments)
					folders.Add (Path.GetDirectoryName (segment.Type.Location));
			}
		}

		static Type Load (PipelineSegment segment)
		{
			Assembly assembly = FindLoaded (segment.Type.AssemblyName) ?? Assembly.LoadFrom (segment.Type.Location);
			return assembly.GetType (segment.Type.FullName, true);
		}

		static Assembly FindLoaded (string name)
		{
			return AppDomain.CurrentDomain.GetAssemblies ().FirstOrDefault (assembly => assembly.FullName == name);
		}

		static Assembly Resolve (object sender, ResolveEventArgs args)
		{
			Assembly loaded = FindLoaded (args.Name);
			if (loaded != null)
				return loaded;
			AssemblyName name = new AssemblyName (args.Name);
			string[] list;
			lock (folders) {
				list = new string [folders.Count];
				folders.CopyTo (list);
			}
			foreach (string folder in list) {
				foreach (string extension in new[] { ".dll", ".exe" }) {
					string file = Path.Combine (folder, name.Name + extension);
					if (File.Exists (file) && AssemblyName.GetAssemblyName (file).FullName == args.Name)
						return Assembly.LoadFrom (file);
				}
			}
			return null;
		}

		public static PermissionSet GetPermissions (AddInSecurityLevel level)
		{
			switch (level) {
			case AddInSecurityLevel.FullTrust:
				return new PermissionSet (System.Security.Permissions.PermissionState.Unrestricted);
			case AddInSecurityLevel.Host:
				return AppDomain.CurrentDomain.PermissionSet.Copy ();
			case AddInSecurityLevel.Internet:
				return PolicyLevel.CreateAppDomainLevel ().GetNamedPermissionSet ("Internet");
			case AddInSecurityLevel.Intranet:
				return PolicyLevel.CreateAppDomainLevel ().GetNamedPermissionSet ("LocalIntranet");
			default:
				throw new ArgumentOutOfRangeException ("level");
			}
		}

		public static void OnContractReleased (ContractBase contract)
		{
			AddInDomainServer server = AddInDomainServer.Current;
			if (server != null && ReferenceEquals (AppDomain.CurrentDomain.GetData (OwnerKey), contract))
				server.RequestUnload ();
		}
	}
}
