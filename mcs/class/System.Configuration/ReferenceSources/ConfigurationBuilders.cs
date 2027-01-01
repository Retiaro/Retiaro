//
// ConfigurationBuilders.cs
//
// The configuration builders of .NET Framework 4.7.1, which the published
// source of System.Configuration uses but does not contain.
// Written from the public documentation.
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//

using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration.Provider;
using System.Xml;

namespace System.Configuration
{
	public abstract class ConfigurationBuilder : ProviderBase
	{
		public virtual XmlNode ProcessRawXml (XmlNode rawXml)
		{
			return rawXml;
		}

		public virtual ConfigurationSection ProcessConfigurationSection (ConfigurationSection configSection)
		{
			return configSection;
		}
	}

	public class ConfigurationBuilderCollection : ProviderCollection
	{
		public override void Add (ProviderBase builder)
		{
			if (builder == null)
				throw new ArgumentNullException ("builder");

			if (!(builder is ConfigurationBuilder))
				throw new ArgumentException (SR.GetString (SR.Config_provider_must_implement_type, typeof (ConfigurationBuilder).ToString ()), "builder");

			base.Add (builder);
		}

		public new ConfigurationBuilder this [string name] {
			get { return (ConfigurationBuilder) base [name]; }
		}
	}

	public class ConfigurationBuilderSettings : ConfigurationElement
	{
		static readonly ConfigurationProperty buildersProp = new ConfigurationProperty (
			null, typeof (ProviderSettingsCollection), null, ConfigurationPropertyOptions.IsDefaultCollection);
		static readonly ConfigurationPropertyCollection properties = new ConfigurationPropertyCollection { buildersProp };

		protected internal override ConfigurationPropertyCollection Properties {
			get { return properties; }
		}

		[ConfigurationProperty ("", IsDefaultCollection = true, Options = ConfigurationPropertyOptions.IsDefaultCollection)]
		public ProviderSettingsCollection Builders {
			get { return (ProviderSettingsCollection) base [buildersProp]; }
		}
	}

	public sealed class ConfigurationBuildersSection : ConfigurationSection
	{
		static readonly ConfigurationProperty buildersProp = new ConfigurationProperty (
			"builders", typeof (ConfigurationBuilderSettings), new ConfigurationBuilderSettings (), ConfigurationPropertyOptions.None);
		static readonly ConfigurationPropertyCollection properties = new ConfigurationPropertyCollection { buildersProp };

		protected internal override ConfigurationPropertyCollection Properties {
			get { return properties; }
		}

		[ConfigurationProperty ("builders", IsDefaultCollection = true)]
		public ProviderSettingsCollection Builders {
			get { return ((ConfigurationBuilderSettings) base [buildersProp]).Builders; }
		}

		public ConfigurationBuilder GetBuilderFromName (string builderName)
		{
			string [] names = builderName.Split (',');
			if (names.Length == 1)
				return CreateBuilder (names [0].Trim ());

			var chain = new ConfigurationBuilderChain ();
			chain.Initialize (builderName, null);
			foreach (string name in names)
				chain.Builders.Add (CreateBuilder (name.Trim ()));
			return chain;
		}

		ConfigurationBuilder CreateBuilder (string name)
		{
			ProviderSettings settings = Builders [name];
			if (settings == null)
				throw new ConfigurationErrorsException (SR.GetString (SR.Config_builder_not_found, name));

			Type type = TypeUtil.GetTypeWithReflectionPermission (settings.Type, true);
			if (!typeof (ConfigurationBuilder).IsAssignableFrom (type))
				throw new ConfigurationErrorsException (SR.GetString (SR.Config_builder_wrong_type, name));

			var builder = (ConfigurationBuilder) TypeUtil.CreateInstanceWithReflectionPermission (type);
			var parameters = new NameValueCollection (settings.Parameters.Count, StringComparer.Ordinal);
			foreach (string key in settings.Parameters)
				parameters [key] = settings.Parameters [key];
			builder.Initialize (settings.Name, parameters);
			return builder;
		}
	}

	class ConfigurationBuilderChain : ConfigurationBuilder
	{
		readonly List<ConfigurationBuilder> builders = new List<ConfigurationBuilder> ();

		public List<ConfigurationBuilder> Builders {
			get { return builders; }
		}

		public override XmlNode ProcessRawXml (XmlNode rawXml)
		{
			foreach (ConfigurationBuilder builder in builders)
				rawXml = builder.ProcessRawXml (rawXml);
			return rawXml;
		}

		public override ConfigurationSection ProcessConfigurationSection (ConfigurationSection configSection)
		{
			foreach (ConfigurationBuilder builder in builders)
				configSection = builder.ProcessConfigurationSection (configSection);
			return configSection;
		}
	}
}

namespace System.Configuration.Internal
{
	public interface IInternalConfigurationBuilderHost
	{
		ConfigurationSection ProcessConfigurationSection (ConfigurationSection configSection, ConfigurationBuilder builder);
		XmlNode ProcessRawXml (XmlNode rawXml, ConfigurationBuilder builder);
	}
}
