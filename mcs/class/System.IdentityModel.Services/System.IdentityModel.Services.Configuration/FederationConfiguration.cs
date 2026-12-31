//
// FederationConfiguration.cs: algorithms and keys of the machineKey section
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
using System.Configuration;
using System.IdentityModel.Configuration;
using System.Security.Cryptography.X509Certificates;
using System.Xml;

namespace System.IdentityModel.Services.Configuration
{
	public class FederationConfiguration
	{
		public static readonly string DefaultFederationConfigurationName = String.Empty;

		string name = DefaultFederationConfigurationName;
		CookieHandler cookieHandler;
		IdentityConfiguration identityConfiguration;
		WsFederationConfiguration wsFederationConfiguration;

		public FederationConfiguration ()
		{
			LoadConfiguration (GetDefaultElement ());
		}

		public FederationConfiguration (bool loadConfig)
		{
			LoadConfiguration (loadConfig ? GetDefaultElement () : null);
		}

		public FederationConfiguration (string federationConfigurationName)
		{
			if (federationConfigurationName == null)
				throw new ArgumentNullException ("federationConfigurationName");
			name = federationConfigurationName;
			LoadConfiguration (GetElements ().GetElement (federationConfigurationName));
		}

		static FederationConfigurationElementCollection GetElements ()
		{
			var section = SystemIdentityModelServicesSection.Current ?? new SystemIdentityModelServicesSection ();
			return section.FederationConfigurationElements;
		}

		static FederationConfigurationElement GetDefaultElement ()
		{
			var elements = GetElements ();
			if (elements.Count == 1)
				foreach (FederationConfigurationElement element in elements)
					return element;
			return elements.GetElement (DefaultFederationConfigurationName);
		}

		static string GetOnlyIdentityConfigurationName ()
		{
			var section = SystemIdentityModelSection.Current;
			if (section != null && section.IdentityConfigurationElements.Count == 1)
				foreach (IdentityConfigurationElement identity in section.IdentityConfigurationElements)
					return identity.Name;
			return null;
		}

		static void CheckIdentityConfigurationName (FederationConfigurationElement element)
		{
			string identityName = element.IdentityConfigurationName;
			if (String.IsNullOrEmpty (identityName))
				return;
			var section = SystemIdentityModelSection.Current;
			if (section != null)
				foreach (IdentityConfigurationElement identity in section.IdentityConfigurationElements)
					if (identity.Name == identityName)
						return;
			throw new ConfigurationErrorsException (String.Format ("ID7016: There is no identityConfiguration element with the name '{0}'.", identityName), element.ElementInformation.Source, element.ElementInformation.LineNumber);
		}

		public virtual bool IsInitialized { get; protected set; }

		public IdentityConfiguration IdentityConfiguration {
			get { return identityConfiguration; }
			set {
				if (value == null)
					throw new ArgumentNullException ("IdentityConfiguration");
				identityConfiguration = value;
			}
		}

		public WsFederationConfiguration WsFederationConfiguration {
			get { return wsFederationConfiguration; }
			set {
				if (value == null)
					throw new ArgumentNullException ("WsFederationConfiguration");
				wsFederationConfiguration = value;
			}
		}

		public CookieHandler CookieHandler {
			get { return cookieHandler; }
			set {
				if (value == null)
					throw new ArgumentNullException ("CookieHandler");
				cookieHandler = value;
			}
		}

		public XmlElement CustomElement { get; set; }

		public string Name {
			get { return name; }
		}

		public X509Certificate2 ServiceCertificate { get; set; }

		public virtual void Initialize ()
		{
			if (IsInitialized)
				throw new InvalidOperationException ("ID7009: The federation configuration is already initialized.");
			if (ServiceCertificate != null)
				identityConfiguration.ServiceCertificate = ServiceCertificate;
			if (!identityConfiguration.IsInitialized)
				identityConfiguration.Initialize ();
			IsInitialized = true;
		}

		protected void LoadConfiguration (FederationConfigurationElement element)
		{
			if (element == null) {
				string only = GetOnlyIdentityConfigurationName ();
				identityConfiguration = only == null ? new IdentityConfiguration () : new IdentityConfiguration (only);
				wsFederationConfiguration = new WsFederationConfiguration ();
				return;
			}

			CheckIdentityConfigurationName (element);
			name = element.Name;
			cookieHandler = element.CookieHandler.GetConfiguredCookieHandler ();
			identityConfiguration = new IdentityConfiguration (String.IsNullOrEmpty (element.IdentityConfigurationName) ? GetOnlyIdentityConfigurationName () ?? String.Empty : element.IdentityConfigurationName);
			wsFederationConfiguration = new WsFederationConfiguration (element.WsFederation);
			Uri issuer;
			if (wsFederationConfiguration.RequireHttps && Uri.TryCreate (wsFederationConfiguration.Issuer, UriKind.Absolute, out issuer) && issuer.Scheme != Uri.UriSchemeHttps)
				throw new ConfigurationErrorsException ("ID1056: The issuer must be an HTTPS address when requireHttps is true.", element.WsFederation.ElementInformation.Source, element.WsFederation.ElementInformation.LineNumber);
			CustomElement = element.CustomElement;
			ServiceCertificate = element.ServiceCertificate.GetCertificate ();
		}
	}
}
