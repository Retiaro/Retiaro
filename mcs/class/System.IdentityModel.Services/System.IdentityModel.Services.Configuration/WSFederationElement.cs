//
// WSFederationElement.cs: algorithms and keys of the machineKey section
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
using System.Configuration;

namespace System.IdentityModel.Services.Configuration
{
	public sealed class WSFederationElement : ConfigurationElement
	{
		readonly Dictionary<string, string> customAttributes = new Dictionary<string, string> ();

		public WSFederationElement ()
		{
		}

		[ConfigurationProperty ("authenticationType", IsRequired = false)]
		public string AuthenticationType {
			get { return (string) this ["authenticationType"]; }
			set { this ["authenticationType"] = value; }
		}

		public Dictionary<string, string> CustomAttributes {
			get { return customAttributes; }
		}

		[ConfigurationProperty ("freshness", DefaultValue = null, IsRequired = false)]
		public string Freshness {
			get { return (string) this ["freshness"]; }
			set { this ["freshness"] = value; }
		}

		[ConfigurationProperty ("homeRealm", IsRequired = false)]
		public string HomeRealm {
			get { return (string) this ["homeRealm"]; }
			set { this ["homeRealm"] = value; }
		}

		[ConfigurationProperty ("issuer", IsRequired = true)]
		public string Issuer {
			get { return (string) this ["issuer"]; }
			set { this ["issuer"] = value; }
		}

		[ConfigurationProperty ("policy", IsRequired = false)]
		public string Policy {
			get { return (string) this ["policy"]; }
			set { this ["policy"] = value; }
		}

		[ConfigurationProperty ("realm", IsRequired = true)]
		public string Realm {
			get { return (string) this ["realm"]; }
			set { this ["realm"] = value; }
		}

		[ConfigurationProperty ("reply", IsRequired = false)]
		public string Reply {
			get { return (string) this ["reply"]; }
			set { this ["reply"] = value; }
		}

		[ConfigurationProperty ("request", IsRequired = false)]
		public string Request {
			get { return (string) this ["request"]; }
			set { this ["request"] = value; }
		}

		[ConfigurationProperty ("requestPtr", IsRequired = false)]
		public string RequestPtr {
			get { return (string) this ["requestPtr"]; }
			set { this ["requestPtr"] = value; }
		}

		[ConfigurationProperty ("resource", IsRequired = false)]
		public string Resource {
			get { return (string) this ["resource"]; }
			set { this ["resource"] = value; }
		}

		[ConfigurationProperty ("signInQueryString", IsRequired = false)]
		public string SignInQueryString {
			get { return (string) this ["signInQueryString"]; }
			set { this ["signInQueryString"] = value; }
		}

		[ConfigurationProperty ("signOutQueryString", IsRequired = false)]
		public string SignOutQueryString {
			get { return (string) this ["signOutQueryString"]; }
			set { this ["signOutQueryString"] = value; }
		}

		[ConfigurationProperty ("signOutReply", IsRequired = false)]
		public string SignOutReply {
			get { return (string) this ["signOutReply"]; }
			set { this ["signOutReply"] = value; }
		}

		[ConfigurationProperty ("passiveRedirectEnabled", DefaultValue = true, IsRequired = false)]
		public bool PassiveRedirectEnabled {
			get { return (bool) this ["passiveRedirectEnabled"]; }
			set { this ["passiveRedirectEnabled"] = value; }
		}

		[ConfigurationProperty ("persistentCookiesOnPassiveRedirects", DefaultValue = false, IsRequired = false)]
		public bool PersistentCookiesOnPassiveRedirects {
			get { return (bool) this ["persistentCookiesOnPassiveRedirects"]; }
			set { this ["persistentCookiesOnPassiveRedirects"] = value; }
		}

		[ConfigurationProperty ("requireHttps", DefaultValue = true, IsRequired = false)]
		public bool RequireHttps {
			get { return (bool) this ["requireHttps"]; }
			set { this ["requireHttps"] = value; }
		}

		public bool IsConfigured {
			get {
				foreach (PropertyInformation property in ElementInformation.Properties)
					if (property.ValueOrigin != PropertyValueOrigin.Default && !String.Empty.Equals (property.Value))
						return true;
				return customAttributes.Count > 0;
			}
		}

		protected override bool OnDeserializeUnrecognizedAttribute (string name, string value)
		{
			customAttributes [name] = value;
			return true;
		}

		protected override void PostDeserialize ()
		{
			base.PostDeserialize ();
			foreach (string name in new [] { "issuer", "realm" })
				if (ElementInformation.Properties [name].ValueOrigin == PropertyValueOrigin.Default)
					throw new ConfigurationErrorsException (String.Format ("Required attribute '{0}' not found.", name), ElementInformation.Source, ElementInformation.LineNumber);
		}
	}
}
