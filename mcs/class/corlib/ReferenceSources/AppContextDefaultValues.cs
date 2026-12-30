using System;
using System.Collections.Generic;
using System.IO;

namespace System
{
	internal static class AppContextDefaultValues
	{
		internal const string SwitchNoAsyncCurrentCulture = "Switch.System.Globalization.NoAsyncCurrentCulture";
		internal static readonly string SwitchEnforceJapaneseEraYearRanges = "Switch.System.Globalization.EnforceJapaneseEraYearRanges";
		internal static readonly string SwitchFormatJapaneseFirstYearAsANumber = "Switch.System.Globalization.FormatJapaneseFirstYearAsANumber";
		internal static readonly string SwitchEnforceLegacyJapaneseDateParsing = "Switch.System.Globalization.EnforceLegacyJapaneseDateParsing";		
		internal const string SwitchThrowExceptionIfDisposedCancellationTokenSource = "Switch.System.Threading.ThrowExceptionIfDisposedCancellationTokenSource";
		internal const string SwitchPreserveEventListnerObjectIdentity = "Switch.System.Diagnostics.EventSource.PreserveEventListnerObjectIdentity";
		internal const string SwitchUseLegacyPathHandling = "Switch.System.IO.UseLegacyPathHandling";
		internal const string SwitchBlockLongPaths = "Switch.System.IO.BlockLongPaths";
		internal const string SwitchDoNotAddrOfCspParentWindowHandle = "Switch.System.Security.Cryptography.DoNotAddrOfCspParentWindowHandle";
		internal const string SwitchSetActorAsReferenceWhenCopyingClaimsIdentity = "Switch.System.Security.ClaimsIdentity.SetActorAsReferenceWhenCopyingClaimsIdentity";

		public static void PopulateDefaultValues () {
		}

#if MOBILE
		public static bool TryGetSwitchOverride (string switchName, out bool overrideValue)
		{
			// The default value for a switch is 'false'
			overrideValue = false;

			return false;
		}
#else
		static Dictionary<string, bool> overrides;

		// Called by AppContext, which holds a lock.
		public static bool TryGetSwitchOverride (string switchName, out bool overrideValue)
		{
			if (overrides == null) {
				// Assigned first: reading the file may look for a switch.
				overrides = new Dictionary<string, bool> ();
				try {
					string file = AppDomain.DefaultDomain.SetupInformation.ConfigurationFile;
					if (file != null && File.Exists (file)) {
						var handler = new OverridesHandler ();
						using (var reader = new StreamReader (file))
							new Mono.Xml.SmallXmlParser ().Parse (reader, handler);
						ParseOverrides (handler.Value);
					}
				} catch {
					// System.Configuration reports the errors of this file.
				}
			}
			return overrides.TryGetValue (switchName, out overrideValue);
		}

		// name=value;name=value
		static void ParseOverrides (string value)
		{
			if (value == null)
				return;
			foreach (string part in value.Split (';')) {
				int i = part.IndexOf ('=');
				bool enabled;
				if (i > 0 && bool.TryParse (part.Substring (i + 1), out enabled))
					overrides [part.Substring (0, i).Trim ()] = enabled;
			}
		}

		// Finds <configuration><runtime><AppContextSwitchOverrides value="..." />
		class OverridesHandler : Mono.Xml.SmallXmlParser.IContentHandler
		{
			readonly List<string> path = new List<string> ();
			public string Value;

			public void OnStartElement (string name, Mono.Xml.SmallXmlParser.IAttrList attrs)
			{
				if (path.Count == 2 && path [1] == "runtime" && name == "AppContextSwitchOverrides")
					Value = attrs.GetValue ("value");
				path.Add (name);
			}

			public void OnEndElement (string name)
			{
				path.RemoveAt (path.Count - 1);
			}

			public void OnStartParsing (Mono.Xml.SmallXmlParser parser) {}
			public void OnEndParsing (Mono.Xml.SmallXmlParser parser) {}
			public void OnProcessingInstruction (string name, string text) {}
			public void OnChars (string text) {}
			public void OnIgnorableWhitespace (string text) {}
		}
#endif
	}
}

