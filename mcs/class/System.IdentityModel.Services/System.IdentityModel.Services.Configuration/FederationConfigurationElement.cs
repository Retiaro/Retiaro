//
// FederationConfigurationElement.cs: algorithms and keys of the machineKey section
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
using System.Xml;

namespace System.IdentityModel.Services.Configuration
{
	public sealed class FederationConfigurationElement : ConfigurationElement
	{
		XmlElement customElement;

		public FederationConfigurationElement ()
		{
		}

		[ConfigurationProperty ("cookieHandler", IsRequired = false)]
		public CookieHandlerElement CookieHandler {
			get { return (CookieHandlerElement) this ["cookieHandler"]; }
			set { this ["cookieHandler"] = value; }
		}

		public XmlElement CustomElement {
			get { return customElement; }
			set { customElement = value; }
		}

		[ConfigurationProperty ("serviceCertificate", IsRequired = false)]
		public ServiceCertificateElement ServiceCertificate {
			get { return (ServiceCertificateElement) this ["serviceCertificate"]; }
			set { this ["serviceCertificate"] = value; }
		}

		[ConfigurationProperty ("name", Options = ConfigurationPropertyOptions.IsKey)]
		public string Name {
			get { return (string) this ["name"]; }
			set { this ["name"] = value; }
		}

		[ConfigurationProperty ("identityConfigurationName", DefaultValue = "", IsRequired = false)]
		public string IdentityConfigurationName {
			get { return (string) this ["identityConfigurationName"]; }
			set { this ["identityConfigurationName"] = value; }
		}

		[ConfigurationProperty ("wsFederation", IsRequired = false)]
		public WSFederationElement WsFederation {
			get { return (WSFederationElement) this ["wsFederation"]; }
			set { this ["wsFederation"] = value; }
		}

		public bool IsConfigured {
			get {
				foreach (PropertyInformation property in ElementInformation.Properties)
					if (IsSet (property))
						return true;
				return customElement != null;
			}
		}

		static bool IsSet (PropertyInformation property)
		{
			var element = property.Value as ConfigurationElement;
			if (element == null)
				return property.ValueOrigin != PropertyValueOrigin.Default && !String.Empty.Equals (property.Value);
			var federation = element as WSFederationElement;
			if (federation != null)
				return federation.IsConfigured;
			foreach (PropertyInformation child in element.ElementInformation.Properties)
				if (child.Value is ConfigurationElement ? IsSet (child) : child.ValueOrigin != PropertyValueOrigin.Default)
					return true;
			return false;
		}

		protected override bool OnDeserializeUnrecognizedElement (string elementName, XmlReader reader)
		{
			var document = new XmlDocument ();
			var element = (XmlElement) document.ReadNode (reader);
			if (customElement == null)
				customElement = element;
			return true;
		}
	}
}
