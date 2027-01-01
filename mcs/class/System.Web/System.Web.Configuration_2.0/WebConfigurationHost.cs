//
// System.Web.Configuration.WebConfigurationHost.cs
//
// Authors:
//  Lluis Sanchez Gual (lluis@novell.com)
//  Marek Habersack <mhabersack@novell.com>
//  Piery Garot <piery@garot.net>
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
// Copyright (C) 2005-2009 Novell, Inc (http://www.novell.com)
//

using System;
using System.Configuration;
using System.Configuration.Internal;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Web.Hosting;
using System.Web.Util;

namespace System.Web.Configuration
{
	class WebConfigurationHost : DelegatingConfigHost
	{
		internal const string MachinePath = "machine";
		internal const string MachineWebPath = "machine/webroot";
		internal const string SitePath = "machine/webroot/site";

		WebConfigurationFileMap map;
		string machineConfig;
		string appVirtualPath;
		bool designTime;

		internal static event Action<string, bool> SaveEvent;

		public WebConfigurationHost ()
		{
			Host = (IInternalConfigHost) Activator.CreateInstance (
				typeof (ConfigurationManager).Assembly.GetType ("System.Configuration.Internal.InternalConfigHost", true), true);
		}

		internal static string GetConfigPath (string virtualPath)
		{
			if (String.IsNullOrEmpty (virtualPath))
				return SitePath;

			if (virtualPath.StartsWith (System.Web.Compilation.BuildManager.FAKE_VIRTUAL_PATH_PREFIX, StringComparison.Ordinal))
				virtualPath = HttpRuntime.AppDomainAppVirtualPath;

			string path = virtualPath;
			if (path [0] == '~')
				path = path.Length > 2 ? UrlUtils.Combine (HttpRuntime.AppDomainAppVirtualPath, path.Substring (2)) : TrimVirtualPath (HttpRuntime.AppDomainAppVirtualPath);
			path = VirtualPathUtility.Normalize ("/" + path).Trim ('/');
			return path.Length == 0 ? SitePath : SitePath + "/" + path;
		}

		internal static string GetConfigPathInApplication (string virtualPath)
		{
			string configPath = GetConfigPath (virtualPath == null ? null : virtualPath.TrimEnd ());
			string application = TrimVirtualPath (HttpRuntime.AppDomainAppVirtualPath);
			return IsAtOrUnder (GetVirtualPath (configPath), application) ? configPath : GetConfigPath (application);
		}

		internal static string GetPathInApplication (string virtualPath)
		{
			string path = GetVirtualPath (GetConfigPath (virtualPath));
			string application = TrimVirtualPath (HttpRuntime.AppDomainAppVirtualPath);
			return IsAtOrUnder (path, application) ? path.Substring (application.Length).TrimStart ('/') : String.Empty;
		}

		static string GetVirtualPath (string configPath)
		{
			if (configPath == null || !configPath.StartsWith (SitePath, StringComparison.OrdinalIgnoreCase))
				return null;
			return configPath.Length == SitePath.Length ? "/" : configPath.Substring (SitePath.Length);
		}

		static string TrimVirtualPath (string virtualPath)
		{
			virtualPath = virtualPath == null ? String.Empty : virtualPath.TrimEnd ('/');
			return virtualPath.Length == 0 ? "/" : virtualPath;
		}

		static bool IsAtOrUnder (string path, string root)
		{
			if (!path.StartsWith (root, StringComparison.OrdinalIgnoreCase))
				return false;
			return path.Length == root.Length || root [root.Length - 1] == '/' || path [root.Length] == '/';
		}

		public override void Init (IInternalConfigRoot configRoot, params object [] hostInitParams)
		{
			Host.Init (configRoot, hostInitParams);
			appVirtualPath = TrimVirtualPath (HttpRuntime.AppDomainAppVirtualPath);
		}

		public override void InitForConfiguration (ref string locationSubPath, out string configPath, out string locationConfigPath,
							   IInternalConfigRoot configRoot, params object [] hostInitConfigurationParams)
		{
			string ignoredPath, ignoredLocation;
			Host.InitForConfiguration (ref locationSubPath, out ignoredPath, out ignoredLocation, configRoot, hostInitConfigurationParams);

			designTime = true;
			var fileMap = (ConfigurationFileMap) hostInitConfigurationParams [0];
			map = fileMap as WebConfigurationFileMap;
			if (fileMap != null)
				machineConfig = fileMap.MachineConfigFilename;

			string path = hostInitConfigurationParams.Length > 1 ? (string) hostInitConfigurationParams [1] : null;
			if (locationSubPath == null && hostInitConfigurationParams.Length > 3)
				locationSubPath = (string) hostInitConfigurationParams [3];
			bool inAnotherApp = hostInitConfigurationParams.Length > 7 && (bool) hostInitConfigurationParams [7];

			if (hostInitConfigurationParams.Length == 1)
				configPath = MachinePath;
			else if (path == null)
				configPath = MachineWebPath;
			else
				configPath = GetConfigPath (map != null ? NormalizeVirtualPath (path) : path);

			if (path == null)
				appVirtualPath = TrimVirtualPath (HttpRuntime.AppDomainAppVirtualPath);
			else if (inAnotherApp)
				appVirtualPath = GetVirtualPath (configPath);
			else if (map != null) {
				string virtualPath = GetVirtualPath (configPath);
				if (FindMapping (virtualPath, false) == null)
					throw new ArgumentOutOfRangeException ("site");
				appVirtualPath = GetMappedApplication (virtualPath);
			} else {
				appVirtualPath = TrimVirtualPath (HttpRuntime.AppDomainAppVirtualPath);
				if (IsAboveApplication (configPath))
					throw new ArgumentOutOfRangeException ("site");
			}

			if (String.IsNullOrEmpty (locationSubPath)) {
				locationSubPath = null;
				locationConfigPath = null;
			} else
				locationConfigPath = GetConfigPathFromLocationSubPath (configPath, locationSubPath);
		}

		public override object CreateConfigurationContext (string configPath, string locationSubPath)
		{
			string path = GetVirtualPath (configPath);
			WebApplicationLevel level = WebApplicationLevel.AboveApplication;
			if (path != null && IsAtOrUnder (path, appVirtualPath))
				level = path.Length == appVirtualPath.Length ? WebApplicationLevel.AtApplication : WebApplicationLevel.BelowApplication;
			return new WebContext (level, path == null ? null : String.Empty, path == null ? null : appVirtualPath, path, locationSubPath, GetConfigPath (appVirtualPath));
		}

		public override object CreateDeprecatedConfigContext (string configPath)
		{
			return new HttpConfigurationContext (GetVirtualPath (configPath));
		}

		public override Type GetConfigType (string typeName, bool throwOnError)
		{
			Type type = HttpApplication.LoadType (typeName);
			return type ?? Type.GetType (typeName, throwOnError);
		}

		public override bool SupportsPath {
			get { return true; }
		}

		public override bool SupportsLocation {
			get { return true; }
		}

		public override bool IsLocationApplicable (string configPath)
		{
			return GetVirtualPath (configPath) != null;
		}

		public override bool IsAboveApplication (string configPath)
		{
			string path = GetVirtualPath (configPath);
			return path == null || (path.Length < appVirtualPath.Length && IsAtOrUnder (appVirtualPath, path));
		}

		public override bool IsTrustedConfigPath (string configPath)
		{
			return true;
		}

		public override string GetConfigPathFromLocationSubPath (string configPath, string locationSubPath)
		{
			if (GetVirtualPath (configPath) == null)
				configPath = SitePath;
			locationSubPath = locationSubPath.Trim ('/');
			return locationSubPath.Length == 0 || locationSubPath == "." ? configPath : configPath + "/" + locationSubPath;
		}

		public override bool IsConfigRecordRequired (string configPath)
		{
			string path = GetVirtualPath (configPath);
			if (path == null || IsAboveApplication (configPath) || path.Length == appVirtualPath.Length)
				return true;
			string file = GetStreamName (configPath);
			string directory = file == null ? null : Path.GetDirectoryName (file);
			return Directory.Exists (directory) && (designTime || !FileUtils.IsOtherName (path, directory));
		}

		public override bool IsDefinitionAllowed (string configPath, ConfigurationAllowDefinition allowDefinition,
							  ConfigurationAllowExeDefinition allowExeDefinition)
		{
			switch (allowDefinition) {
			case ConfigurationAllowDefinition.MachineOnly:
				return configPath.Length <= MachinePath.Length;
			case ConfigurationAllowDefinition.MachineToWebRoot:
				return GetVirtualPath (configPath) == null;
			case ConfigurationAllowDefinition.MachineToApplication:
				string path = GetVirtualPath (configPath);
				return path == null || path.Length == appVirtualPath.Length || IsAboveApplication (configPath);
			default:
				return true;
			}
		}

		public override void VerifyDefinitionAllowed (string configPath, ConfigurationAllowDefinition allowDefinition,
							      ConfigurationAllowExeDefinition allowExeDefinition, IConfigErrorInfo errorInfo)
		{
			if (IsDefinitionAllowed (configPath, allowDefinition, allowExeDefinition))
				return;

			string message;
			switch (allowDefinition) {
			case ConfigurationAllowDefinition.MachineOnly:
				message = SR.Config_allow_definition_error_machine;
				break;
			case ConfigurationAllowDefinition.MachineToWebRoot:
				message = SR.Config_allow_definition_error_webroot;
				break;
			default:
				message = SR.Config_allow_definition_error_application;
				break;
			}
			throw new ConfigurationErrorsException (SR.GetString (message), errorInfo.Filename, errorInfo.LineNumber);
		}

		public override string GetStreamName (string configPath)
		{
			string path = GetVirtualPath (configPath);
			if (path == null) {
				string machine = machineConfig ?? RuntimeEnvironment.SystemConfigurationFile;
				if (String.Equals (configPath, MachinePath, StringComparison.OrdinalIgnoreCase))
					return machine;
				return ApplicationHost.FindWebConfig (Path.GetDirectoryName (machine));
			}

			if (IsAboveApplication (configPath))
				return null;

			string dir = MapPath (path);
			if (dir == null)
				return null;
			return (map != null ? ApplicationHost.FindWebConfig (dir) : GetWebConfigFileName (dir)) ?? Path.Combine (dir, "web.config");
		}

		public override Stream OpenStreamForWrite (string streamName, string templateStreamName, ref object writeContext)
		{
			OnSave (streamName, true);
			try {
				return Host.OpenStreamForWrite (streamName, templateStreamName, ref writeContext);
			} catch {
				OnSave (streamName, false);
				throw;
			}
		}

		public override void WriteCompleted (string streamName, bool success, object writeContext)
		{
			try {
				Host.WriteCompleted (streamName, success, writeContext);
			} finally {
				OnSave (streamName, false);
			}
		}

		static void OnSave (string streamName, bool start)
		{
			Action<string, bool> handler = SaveEvent;
			if (handler != null)
				handler (streamName, start);
		}

		string MapPath (string virtualPath)
		{
			if (map != null)
				return MapPathFromMapper (virtualPath);

			string root = HttpRuntime.AppDomainAppVirtualPath;
			if (root != null)
				root = TrimVirtualPath (root);
			if (root != null && virtualPath.Length == root.Length && IsAtOrUnder (virtualPath, root))
				return HttpRuntime.AppDomainAppPath;

			HttpContext context = HttpContext.Current;
			if (context != null && context.Request != null)
				return context.Request.MapPath (virtualPath);

			if (root != null && IsAtOrUnder (virtualPath, root))
				return Path.Combine (HttpRuntime.AppDomainAppPath, virtualPath.Substring (root.Length).TrimStart ('/').Replace ('/', Path.DirectorySeparatorChar));

			return root == null ? virtualPath : null;
		}

		string NormalizeVirtualPath (string virtualPath)
		{
			if (String.IsNullOrEmpty (virtualPath))
				virtualPath = ".";
			else
				virtualPath = virtualPath.Trim ();

			if (virtualPath [0] == '~' && virtualPath.Length > 2 && virtualPath [1] == '/')
				virtualPath = virtualPath.Substring (1);

			if (Path.DirectorySeparatorChar != '/')
				virtualPath = virtualPath.Replace (Path.DirectorySeparatorChar, '/');

			if (!UrlUtils.IsRooted (virtualPath) && map.VirtualDirectories.Count > 0)
				virtualPath = UrlUtils.Combine (map.VirtualDirectories [0].VirtualDirectory, virtualPath);
			return UrlUtils.Canonic (virtualPath);
		}

		VirtualDirectoryMapping FindMapping (string virtualPath, bool applicationOnly)
		{
			VirtualDirectoryMapping best = null;
			for (int i = 0; i < map.VirtualDirectories.Count; i++) {
				VirtualDirectoryMapping mapping = map.VirtualDirectories.Get (i);
				if ((mapping.IsAppRoot || !applicationOnly) && IsAtOrUnder (virtualPath, mapping.VirtualDirectory) &&
				    (best == null || mapping.VirtualDirectory.Length > best.VirtualDirectory.Length))
					best = mapping;
			}
			return best;
		}

		string GetMappedApplication (string virtualPath)
		{
			VirtualDirectoryMapping mapping = FindMapping (virtualPath, true);
			return mapping == null ? "/" : mapping.VirtualDirectory;
		}

		string MapPathFromMapper (string virtualPath)
		{
			VirtualDirectoryMapping best = FindMapping (virtualPath, false);
			if (best == null)
				return null;
			return Path.Combine (best.PhysicalDirectory, virtualPath.Substring (best.VirtualDirectory.Length).TrimStart ('/').Replace ('/', Path.DirectorySeparatorChar));
		}

		internal static string GetWebConfigFileName (string dir)
		{
			AppDomain domain = AppDomain.CurrentDomain;
			bool hosted = (domain.GetData (ApplicationHost.MonoHostedDataKey) as string) == "yes";

			if (hosted)
				return ApplicationHost.FindWebConfig (dir);

			Assembly asm = Assembly.GetEntryAssembly () ?? Assembly.GetCallingAssembly ();
			string name = Path.GetFileName (asm.Location);
			foreach (string extension in new string [] { ".config", ".Config" }) {
				string file = Path.Combine (domain.BaseDirectory, name + extension);
				if (File.Exists (file))
					return file;
			}
			return null;
		}
	}
}
