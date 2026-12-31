//
// FederatedAuthentication.cs: algorithms and keys of the machineKey section
//
// Authors:
//   Piery Garot <piery@garot.net>
//
// (C) 2026 Piery Garot
//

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
using System.IdentityModel.Services.Configuration;
using System.Web;

namespace System.IdentityModel.Services
{
	public static class FederatedAuthentication
	{
		static readonly object configurationLock = new object ();
		static FederationConfiguration federationConfiguration;

		public static event EventHandler<FederationConfigurationCreatedEventArgs> FederationConfigurationCreated;

		public static FederationConfiguration FederationConfiguration {
			get {
				lock (configurationLock) {
					if (federationConfiguration == null)
						federationConfiguration = CreateConfiguration ();
					return federationConfiguration;
				}
			}
		}

		static FederationConfiguration CreateConfiguration ()
		{
			var args = new FederationConfigurationCreatedEventArgs (new FederationConfiguration ());
			var handler = FederationConfigurationCreated;
			if (handler != null)
				handler (null, args);
			var configuration = args.FederationConfiguration;
			if (configuration == null)
				throw new InvalidOperationException ("A handler of the FederationConfigurationCreated event set the federation configuration to null.");
			if (!configuration.IsInitialized)
				configuration.Initialize ();
			return configuration;
		}

		public static ClaimsAuthorizationModule ClaimsAuthorizationModule {
			get { return GetHttpModule<ClaimsAuthorizationModule> (); }
		}

		public static SessionAuthenticationModule SessionAuthenticationModule {
			get { return GetHttpModule<SessionAuthenticationModule> (); }
		}

		public static WSFederationAuthenticationModule WSFederationAuthenticationModule {
			get { return GetHttpModule<WSFederationAuthenticationModule> (); }
		}

		public static T GetHttpModule<T> () where T : class, IHttpModule
		{
			var context = HttpContext.Current;
			if (context == null)
				throw new InvalidOperationException ("ID1061: There is no current HTTP context.");
			if (context.ApplicationInstance == null)
				return null;
			var modules = context.ApplicationInstance.Modules;
			for (int i = 0; i < modules.Count; i++) {
				var module = modules [i] as T;
				if (module != null)
					return module;
			}
			return null;
		}
	}
}
