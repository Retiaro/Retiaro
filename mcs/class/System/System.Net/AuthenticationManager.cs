//
// System.Net.AuthenticationManager.cs
//
// Author:
// 	Miguel de Icaza (miguel@ximian.com)
//	Gonzalo Paniagua Javier (gonzalo@ximian.com)
//
// (C) 2002,2003 Ximian, Inc. (http://www.ximian.com)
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

using System.Collections;
using System.Collections.Specialized;
using System.Configuration;
using System.Net.Configuration;

namespace System.Net
{
	public class AuthenticationManager {
		static ArrayList modules;
		static object locker = new object ();

		private AuthenticationManager ()
		{
		}

		static void EnsureModules ()
		{
			lock (locker) {
				if (modules != null)
					return;
				
				modules = new ArrayList ();
#if MOBILE
				modules.Add (new NtlmClient ());
				modules.Add (new DigestClient ());
				modules.Add (new BasicClient ());
#elif CONFIGURATION_DEP
				object cfg = ConfigurationManager.GetSection ("system.net/authenticationModules");
				AuthenticationModulesSection s = cfg as AuthenticationModulesSection;
				if (s != null) {
					foreach (AuthenticationModuleElement element in s.AuthenticationModules) {
						IAuthenticationModule module = null;
						try {
							Type type = Type.GetType (element.Type, true);
							module = (IAuthenticationModule) Activator.CreateInstance (type);
						} catch {}
						if (module != null)
							modules.Add (module);
					}
				}
#else
#pragma warning disable 618
				ConfigurationSettings.GetConfig ("system.net/authenticationModules");
#pragma warning restore 618
#endif
			}
		}
		
		static ICredentialPolicy credential_policy = null;
		
		public static ICredentialPolicy CredentialPolicy
		{
			get {
				return(credential_policy);
							}
			set {
				credential_policy = value;
			}
		}
		
		static readonly SpnDictionary target_names = new SpnDictionary ();

		public static StringDictionary CustomTargetNameDictionary
		{
			get {
				return target_names;
			}
		}

		// The name of the service to ask for in Kerberos and NTLM.
		internal static SpnToken GetTargetName (Uri uri, Func<SpnToken> create)
		{
			string key = uri.GetParts (UriComponents.Scheme | UriComponents.Host | UriComponents.Port | UriComponents.Path, UriFormat.SafeUnescaped);
			SpnToken token = target_names.InternalGet (key);
			if (token != null && token.Spn != null)
				return token;
			token = create ();
			// WCF asks for this name after a mutual authentication.
			target_names.InternalSet (uri.GetParts (UriComponents.SchemeAndServer, UriFormat.SafeUnescaped) + "/", token);
			return token;
		}

		public static IEnumerator RegisteredModules {
			get {
				EnsureModules ();
				return modules.GetEnumerator ();
			}
		}

		internal static bool OSSupportsExtendedProtection {
			get {
				return SspiServerContext.SupportsExtendedProtection;
			}
		}

		internal static void Clear ()
		{
			EnsureModules ();
			lock (modules)
				modules.Clear ();
		}
		
		public static Authorization Authenticate (string challenge, WebRequest request, ICredentials credentials)
		{
			if (request == null)
				throw new ArgumentNullException ("request");

			if (credentials == null)
				throw new ArgumentNullException ("credentials");

			if (challenge == null)
				throw new ArgumentNullException ("challenge");

			IAuthenticationModule module = null;
			return Authenticate (new string [] { challenge }, request, credentials, ref module);
		}

		// The order of the modules decides, not the order in which the server lists
		// its challenges. Once a module has started a handshake, only this module
		// can go on with it.
		internal static Authorization Authenticate (string[] challenges, WebRequest request, ICredentials credentials, ref IAuthenticationModule module)
		{
			IAuthenticationModule[] candidates;
			if (module != null) {
				candidates = new IAuthenticationModule [] { module };
			} else {
				EnsureModules ();
				lock (modules)
					candidates = (IAuthenticationModule[]) modules.ToArray (typeof (IAuthenticationModule));
			}

			foreach (IAuthenticationModule mod in candidates) {
				foreach (string challenge in challenges) {
					Authorization auth = mod.Authenticate (challenge, request, credentials);
					if (auth == null)
						continue;

					auth.ModuleAuthenticationType = mod.AuthenticationType;
					module = mod;
					return auth;
				}
			}

			return null;
		}

		public static Authorization PreAuthenticate (WebRequest request, ICredentials credentials)
		{
			if (request == null)
				throw new ArgumentNullException ("request");

			if (credentials == null)
				return null;

			EnsureModules ();
			lock (modules) {
				foreach (IAuthenticationModule mod in modules) {
					Authorization auth = mod.PreAuthenticate (request, credentials);
					if (auth == null)
						continue;

					auth.ModuleAuthenticationType = mod.AuthenticationType;
					return auth;
				}
			}

			return null;
		}

		public static void Register (IAuthenticationModule authenticationModule)
		{
			if (authenticationModule == null)
				throw new ArgumentNullException ("authenticationModule");

			DoUnregister (authenticationModule.AuthenticationType, false);
			lock (modules)
				modules.Add (authenticationModule);
		}

		public static void Unregister (IAuthenticationModule authenticationModule)
		{
			if (authenticationModule == null)
				throw new ArgumentNullException ("authenticationModule");

			DoUnregister (authenticationModule.AuthenticationType, true);
		}

		public static void Unregister (string authenticationScheme)
		{
			if (authenticationScheme == null)
				throw new ArgumentNullException ("authenticationScheme");
			
			DoUnregister (authenticationScheme, true);
		}

		static void DoUnregister (string authenticationScheme, bool throwEx)
		{
			EnsureModules ();
			lock (modules) {
				IAuthenticationModule module = null;
				foreach (IAuthenticationModule mod in modules) {
					string modtype = mod.AuthenticationType;
					if (String.Compare (modtype, authenticationScheme, true) == 0) {
						module = mod;
						break;
					}
				}

				if (module == null) {
					if (throwEx)
						throw new InvalidOperationException ("Scheme not registered.");
				} else {
					modules.Remove (module);
				}
			}
		}
	}
}

