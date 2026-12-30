//
// Configuration, for the assemblies that do not use the reference source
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

using System.Configuration;
using System.ServiceModel.Channels;
using System.ServiceModel.Description;

namespace System.ServiceModel.Configuration
{
	static class ConfigUtil
	{
		internal static BindingsSection BindingsSection {
			get { return (BindingsSection) ConfigurationHelpers.GetSection (ConfigurationStrings.BindingsSectionGroupPath); }
		}

		internal static ClientSection ClientSection {
			get { return ClientSection.GetSection (); }
		}

		internal static Binding CreateBinding (string binding, string bindingConfiguration)
		{
			// Never the default binding in place of a missing one: it may be less secure.
			Binding b = ConfigLoader.LookupBinding (binding, bindingConfiguration);
			if (b == null)
				throw new ConfigurationErrorsException (string.Format ("The configuration '{1}' of the binding '{0}' was not found.", binding, bindingConfiguration));
			return b;
		}

		static EndpointAddress CreateEndpointAddress (Uri address, IdentityElement identity, AddressHeaderCollection headers)
		{
			return new EndpointAddress (address, ConfigLoader.LoadIdentity (identity), headers);
		}

		internal static EndpointAddress CreateEndpointAddress (this ChannelEndpointElement element)
		{
			return CreateEndpointAddress (element.Address, element.Identity, element.Headers.Headers);
		}

		internal static EndpointAddress CreateEndpointAddress (this ServiceEndpointElement element)
		{
			return CreateEndpointAddress (element.Address, element.Identity, element.Headers.Headers);
		}
	}
}
