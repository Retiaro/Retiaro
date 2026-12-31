//
// FederationManagement.cs: algorithms and keys of the machineKey section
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
using System.Collections.ObjectModel;
using System.IdentityModel.Metadata;
using System.IdentityModel.Protocols.WSTrust;
using System.IdentityModel.Tokens;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using System.Xml;

namespace System.IdentityModel.Services
{
	public static class FederationManagement
	{
		public static XmlReader CreateApplicationFederationMetadata (Uri applicationUri, X509Certificate2 certificate, Collection<DisplayClaim> claimsRequired, ApplicationType applicationType, Collection<Uri> audienceUris)
		{
			if (applicationUri == null)
				throw new ArgumentNullException ("applicationUri");

			var descriptor = new ApplicationServiceDescriptor ();
			var address = new EndpointReference (applicationUri.AbsoluteUri);
			descriptor.TargetScopes.Add (address);
			if (audienceUris != null)
				foreach (Uri uri in audienceUris)
					if (uri != applicationUri)
						descriptor.TargetScopes.Add (new EndpointReference (uri.AbsoluteUri));
			descriptor.Endpoints.Add (address);
			if (applicationType == ApplicationType.AspNetWebApplication)
				descriptor.PassiveRequestorEndpoints.Add (address);
			if (claimsRequired != null)
				foreach (DisplayClaim claim in claimsRequired)
					descriptor.ClaimTypesRequested.Add (new DisplayClaim (claim.ClaimType) { Optional = true, WriteOptionalAttribute = true });
			switch (applicationType) {
			case ApplicationType.AspNetWebApplication:
				descriptor.ProtocolsSupported.Add (new Uri ("http://docs.oasis-open.org/wsfed/federation/200706"));
				break;
			case ApplicationType.WcfServiceApplication:
				descriptor.ProtocolsSupported.Add (new Uri ("http://schemas.xmlsoap.org/ws/2005/02/trust"));
				descriptor.ProtocolsSupported.Add (new Uri ("http://docs.oasis-open.org/ws-sx/ws-trust/200512"));
				break;
			}

			var entity = new EntityDescriptor (new EntityId (applicationUri.AbsoluteUri));
			entity.RoleDescriptors.Add (descriptor);
			if (certificate != null) {
				descriptor.Keys.Add (new KeyDescriptor (new SecurityKeyIdentifier (new X509RawDataKeyIdentifierClause (certificate))) { Use = KeyType.Encryption });
				entity.SigningCredentials = new X509SigningCredentials (certificate);
			}

			var stream = new MemoryStream ();
			new MetadataSerializer ().WriteMetadata (stream, entity);
			stream.Position = 0;
			return XmlReader.Create (stream);
		}

		public static XmlReader UpdateIdentityProviderTrustInfo (XmlReader metadataReader, XmlReader inputConfiguration, bool claimsOfferedUpdate)
		{
			return UpdateIdentityProviderTrustInfo (metadataReader, inputConfiguration, claimsOfferedUpdate, new MetadataSerializer ());
		}

		public static XmlReader UpdateIdentityProviderTrustInfo (XmlReader metadataReader, XmlReader inputConfiguration, bool claimsOfferedUpdate, MetadataSerializer metadataSerializer)
		{
			var provider = ReadIdentityProvider (metadataReader, inputConfiguration, metadataSerializer);
			if (provider == null && !claimsOfferedUpdate)
				return null;
			CheckIdentityProvider (provider);
			var configuration = LoadIdentityConfiguration (inputConfiguration);
			bool changed = UpdateIssuerNameRegistry (configuration, provider);
			if (claimsOfferedUpdate) {
				var old = configuration ["applicationService"];
				if (old != null)
					configuration.RemoveChild (old);
				AppendElement (configuration, "applicationService").AppendChild (CreateClaimTypesOffered (configuration.OwnerDocument, provider));
				changed = true;
			}
			return changed ? new XmlNodeReader (configuration.OwnerDocument) : null;
		}

		class IdentityProvider
		{
			public string Name;
			public SecurityTokenServiceDescriptor Descriptor;
		}

		static IdentityProvider ReadIdentityProvider (XmlReader metadataReader, XmlReader inputConfiguration, MetadataSerializer metadataSerializer)
		{
			if (metadataReader == null)
				throw new ArgumentNullException ("metadataReader");
			if (inputConfiguration == null)
				throw new ArgumentNullException ("inputConfiguration");
			if (metadataSerializer == null)
				throw new ArgumentNullException ("metadataSerializer");

			return FindIdentityProvider (metadataSerializer.ReadMetadata (metadataReader));
		}

		static void CheckIdentityProvider (IdentityProvider provider)
		{
			if (provider == null)
				throw new InvalidOperationException ("The metadata does not describe a security token service.");
		}

		static IdentityProvider FindIdentityProvider (MetadataBase metadata)
		{
			var entity = metadata as EntityDescriptor;
			if (entity != null) {
				foreach (RoleDescriptor role in entity.RoleDescriptors) {
					var descriptor = role as SecurityTokenServiceDescriptor;
					if (descriptor != null)
						return new IdentityProvider { Name = entity.EntityId.Id, Descriptor = descriptor };
				}
				return null;
			}
			var entities = metadata as EntitiesDescriptor;
			if (entities == null)
				return null;
			IdentityProvider last = null;
			foreach (EntityDescriptor child in entities.ChildEntities)
				last = FindIdentityProvider (child) ?? last;
			return last;
		}

		static XmlElement LoadIdentityConfiguration (XmlReader inputConfiguration)
		{
			var document = new XmlDocument ();
			document.Load (inputConfiguration);
			if (document.DocumentElement.Name != "configuration")
				throw new InvalidOperationException ("The root element of the configuration must be 'configuration'.");

			var section = GetOrAppend (document.DocumentElement, "system.identityModel");
			foreach (XmlNode node in section.ChildNodes) {
				var element = node as XmlElement;
				if (element != null && element.Name == "identityConfiguration" && element.GetAttribute ("name").Length == 0)
					return element;
			}
			return AppendElement (section, "identityConfiguration");
		}

		static XmlElement GetOrAppend (XmlElement parent, string name)
		{
			return parent [name] ?? AppendElement (parent, name);
		}

		static XmlElement AppendElement (XmlElement parent, string name)
		{
			return (XmlElement) parent.AppendChild (parent.OwnerDocument.CreateElement (name));
		}

		static bool UpdateIssuerNameRegistry (XmlElement configuration, IdentityProvider provider)
		{
			var thumbprints = GetSigningThumbprints (provider.Descriptor);
			if (thumbprints.Count == 0)
				return false;

			string registryType = typeof (ConfigurationBasedIssuerNameRegistry).AssemblyQualifiedName;
			var registry = configuration ["issuerNameRegistry"];
			if (registry != null && registry.HasAttribute ("type")) {
				if (registry.GetAttribute ("type") != registryType)
					return true;
				configuration.AppendChild (registry);
				RemoveIssuer (GetOrAppend (registry, "trustedIssuers"), provider.Name);
			} else {
				AppendElement (configuration, "issuerNameRegistry").SetAttribute ("type", registryType);
				registry = configuration ["issuerNameRegistry"];
			}

			var issuers = GetOrAppend (registry, "trustedIssuers");
			foreach (string thumbprint in thumbprints) {
				if (ContainsThumbprint (issuers, thumbprint))
					continue;
				var issuer = AppendElement (issuers, "add");
				issuer.SetAttribute ("thumbprint", thumbprint);
				issuer.SetAttribute ("name", provider.Name);
			}
			return true;
		}

		static List<string> GetSigningThumbprints (SecurityTokenServiceDescriptor descriptor)
		{
			var thumbprints = new List<string> ();
			foreach (KeyDescriptor key in descriptor.Keys) {
				if (key.Use == KeyType.Encryption || key.KeyInfo == null)
					continue;
				foreach (SecurityKeyIdentifierClause clause in key.KeyInfo) {
					var certificate = clause as X509RawDataKeyIdentifierClause;
					if (certificate != null)
						thumbprints.Add (new X509Certificate2 (certificate.GetX509RawData ()).Thumbprint);
				}
			}
			return thumbprints;
		}

		static void RemoveIssuer (XmlElement issuers, string name)
		{
			for (int i = issuers.ChildNodes.Count - 1; i >= 0; i--) {
				var issuer = issuers.ChildNodes [i] as XmlElement;
				if (issuer != null && issuer.Name == "add" && issuer.GetAttribute ("name") == name)
					issuers.RemoveChild (issuer);
			}
		}

		static bool ContainsThumbprint (XmlElement issuers, string thumbprint)
		{
			foreach (XmlNode node in issuers.ChildNodes) {
				var issuer = node as XmlElement;
				if (issuer != null && issuer.Name == "add" && String.Equals (issuer.GetAttribute ("thumbprint"), thumbprint, StringComparison.OrdinalIgnoreCase))
					return true;
			}
			return false;
		}

		static XmlElement CreateClaimTypesOffered (XmlDocument document, IdentityProvider provider)
		{
			var claims = document.CreateElement ("claimTypeRequired");
			claims.AppendChild (document.CreateComment ("Claims offered by '" + provider.Name.Replace ("--", "- -") + "'. Keep the ones that the application needs, then update its federation metadata."));
			foreach (DisplayClaim claim in provider.Descriptor.ClaimTypesOffered) {
				var element = AppendElement (claims, "claimType");
				element.SetAttribute ("type", claim.ClaimType);
				element.SetAttribute ("optional", claim.Optional ? "true" : "false");
			}
			return claims;
		}

		public static void UpdateIdentityProviderTrustInfo (XmlReader metadataReader, XmlReader inputConfiguration, out XmlNodeReader newIssuerNameRegistry, out XmlNodeReader claimTypesOffered)
		{
			UpdateIdentityProviderTrustInfo (metadataReader, inputConfiguration, out newIssuerNameRegistry, out claimTypesOffered, new MetadataSerializer ());
		}

		public static void UpdateIdentityProviderTrustInfo (XmlReader metadataReader, XmlReader inputConfiguration, out XmlNodeReader newIssuerNameRegistry, out XmlNodeReader claimTypesOffered, MetadataSerializer metadataSerializer)
		{
			newIssuerNameRegistry = null;
			claimTypesOffered = null;
			var provider = ReadIdentityProvider (metadataReader, inputConfiguration, metadataSerializer);
			CheckIdentityProvider (provider);
			var configuration = LoadIdentityConfiguration (inputConfiguration);
			UpdateIssuerNameRegistry (configuration, provider);
			var registry = configuration ["issuerNameRegistry"];
			if (registry != null)
				newIssuerNameRegistry = new XmlNodeReader (registry);
			claimTypesOffered = new XmlNodeReader (CreateClaimTypesOffered (configuration.OwnerDocument, provider));
		}
	}
}
