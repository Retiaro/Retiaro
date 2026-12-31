//
// FederationConfigurationElementCollection.cs: algorithms and keys of the machineKey section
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
	[ConfigurationCollection (typeof (FederationConfigurationElement), AddItemName = "federationConfiguration", CollectionType = ConfigurationElementCollectionType.BasicMap)]
	public sealed class FederationConfigurationElementCollection : ConfigurationElementCollection
	{
		public FederationConfigurationElementCollection ()
		{
		}

		protected override bool ThrowOnDuplicate {
			get { return true; }
		}

		protected override ConfigurationElement CreateNewElement ()
		{
			return new FederationConfigurationElement ();
		}

		protected override object GetElementKey (ConfigurationElement element)
		{
			if (element == null)
				throw new ArgumentNullException ("element");
			var configuration = element as FederationConfigurationElement;
			if (configuration == null)
				throw new InvalidOperationException ("The element is not a FederationConfigurationElement.");
			return configuration.Name;
		}

		public FederationConfigurationElement GetElement (string name)
		{
			if (name == null)
				throw new ArgumentNullException ("name");
			var element = (FederationConfigurationElement) BaseGet (name);
			if (element == null && name != FederationConfiguration.DefaultFederationConfigurationName)
				throw new InvalidOperationException (String.Format ("ID7012: There is no federationConfiguration element with the name '{0}'.", name));
			return element;
		}

		static Exception CreateDuplicateException (ConfigurationElement element, string name)
		{
			var error = new InvalidOperationException (String.Format ("ID7023: There is more than one federationConfiguration element with the name '{0}'.", name));
			return new ConfigurationErrorsException (error.Message, error, element.ElementInformation.Source, element.ElementInformation.LineNumber);
		}

		protected override void BaseAdd (ConfigurationElement element)
		{
			string name = (string) GetElementKey (element);
			if (BaseGet (name) != null)
				throw CreateDuplicateException (element, name);
			base.BaseAdd (element);
		}
	}
}
