//
// WsFederationConfiguration.cs: algorithms and keys of the machineKey section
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
using System.Collections.Generic;
using System.Xml;

namespace System.IdentityModel.Services.Configuration
{
	public class WsFederationConfiguration
	{
		public const int DefaultMaxArrayLength = 2097152;
		public const int DefaultMaxStringContentLength = 2097152;
		public const bool DefaultPassiveRedirectEnabled = true;
		public const bool DefaultPersistentCookiesOnPassiveRedirects = false;
		public const bool DefaultRequireHttps = true;
		public const string DefaultFreshness = null;

		readonly Dictionary<string, string> customAttributes = new Dictionary<string, string> ();
		string issuer;
		string realm;
		XmlDictionaryReaderQuotas quotas = new XmlDictionaryReaderQuotas {
			MaxArrayLength = DefaultMaxArrayLength,
			MaxStringContentLength = DefaultMaxStringContentLength
		};

		internal WsFederationConfiguration ()
		{
			AuthenticationType = String.Empty;
			Freshness = DefaultFreshness;
			HomeRealm = String.Empty;
			Policy = String.Empty;
			Reply = String.Empty;
			Request = String.Empty;
			RequestPtr = String.Empty;
			Resource = String.Empty;
			SignInQueryString = String.Empty;
			SignOutQueryString = String.Empty;
			SignOutReply = String.Empty;
			PassiveRedirectEnabled = DefaultPassiveRedirectEnabled;
			PersistentCookiesOnPassiveRedirects = DefaultPersistentCookiesOnPassiveRedirects;
			RequireHttps = DefaultRequireHttps;
		}

		public WsFederationConfiguration (string issuer, string realm) : this ()
		{
			if (issuer == null)
				throw new ArgumentNullException ("issuer");
			if (realm == null)
				throw new ArgumentNullException ("realm");
			Issuer = issuer;
			Realm = realm;
		}

		public WsFederationConfiguration (WSFederationElement federationElement)
		{
			if (federationElement == null)
				throw new ArgumentNullException ("federationElement");
			AuthenticationType = federationElement.AuthenticationType;
			foreach (var attribute in federationElement.CustomAttributes)
				customAttributes.Add (attribute.Key, attribute.Value);
			Freshness = federationElement.Freshness;
			HomeRealm = federationElement.HomeRealm;
			Issuer = federationElement.Issuer;
			Policy = federationElement.Policy;
			Realm = federationElement.Realm;
			Reply = federationElement.Reply;
			Request = federationElement.Request;
			RequestPtr = federationElement.RequestPtr;
			Resource = federationElement.Resource;
			SignInQueryString = federationElement.SignInQueryString;
			SignOutQueryString = federationElement.SignOutQueryString;
			SignOutReply = federationElement.SignOutReply;
			PassiveRedirectEnabled = federationElement.PassiveRedirectEnabled;
			PersistentCookiesOnPassiveRedirects = federationElement.PersistentCookiesOnPassiveRedirects;
			RequireHttps = federationElement.RequireHttps;
		}

		public string AuthenticationType { get; set; }

		public Dictionary<string, string> CustomAttributes {
			get { return customAttributes; }
		}

		public string Freshness { get; set; }

		public string HomeRealm { get; set; }

		public string Issuer {
			get { return issuer; }
			set {
				if (value == null)
					throw new ArgumentNullException ("value");
				issuer = value;
			}
		}

		public string Policy { get; set; }

		public string Realm {
			get { return realm; }
			set {
				if (value == null)
					throw new ArgumentNullException ("value");
				realm = value;
			}
		}

		public string Reply { get; set; }

		public string Request { get; set; }

		public string RequestPtr { get; set; }

		public string Resource { get; set; }

		public string SignInQueryString { get; set; }

		public string SignOutQueryString { get; set; }

		public string SignOutReply { get; set; }

		public bool PassiveRedirectEnabled { get; set; }

		public bool PersistentCookiesOnPassiveRedirects { get; set; }

		public bool RequireHttps { get; set; }

		public XmlDictionaryReaderQuotas XmlDictionaryReaderQuotas {
			get { return quotas; }
			set {
				if (value == null)
					throw new ArgumentNullException ("value");
				quotas = value;
			}
		}
	}
}
