//
// SystemIdentityModelServicesSection.cs: algorithms and keys of the machineKey section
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

namespace System.IdentityModel.Services.Configuration
{
	public sealed class SystemIdentityModelServicesSection : ConfigurationSection
	{
		public const string SectionName = "system.identityModel.services";

		public SystemIdentityModelServicesSection ()
		{
		}

		public static SystemIdentityModelServicesSection Current {
			get { return ConfigurationManager.GetSection (SectionName) as SystemIdentityModelServicesSection; }
		}

		public static FederationConfigurationElement DefaultFederationConfigurationElement {
			get {
				var section = Current;
				return section == null ? null : section.FederationConfigurationElements.GetElement (FederationConfiguration.DefaultFederationConfigurationName);
			}
		}

		[ConfigurationProperty ("", Options = ConfigurationPropertyOptions.IsDefaultCollection)]
		public FederationConfigurationElementCollection FederationConfigurationElements {
			get { return (FederationConfigurationElementCollection) this [""]; }
		}
	}
}
