namespace System
{
	static class LocalAppContextSwitches
	{
		internal static bool AllowUserConfigFilesToLoadWhenSearchingForWellKnownSqlClientFactories {
			get {
				bool enabled;
				return AppContext.TryGetSwitch ("Switch.System.Configuration.AllowUserConfigFilesToLoadWhenSearchingForWellKnownSqlClientFactories", out enabled) && enabled;
			}
		}
	}
}

namespace System.Configuration
{
	static class ConfigurationStringConstants
	{
		internal const string WinformsApplicationConfigurationSectionName = "System.Windows.Forms.ApplicationConfigurationSection";
	}
}
