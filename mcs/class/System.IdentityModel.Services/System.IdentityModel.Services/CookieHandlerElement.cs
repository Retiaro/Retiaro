//
// CookieHandlerElement.cs: algorithms and keys of the machineKey section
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
using System.IdentityModel.Configuration;

namespace System.IdentityModel.Services
{
	public class CookieHandlerElement : ConfigurationElement
	{
		public CookieHandlerElement ()
		{
		}

		[ConfigurationProperty ("mode", DefaultValue = CookieHandlerMode.Default, IsRequired = false)]
		public CookieHandlerMode Mode {
			get { return (CookieHandlerMode) this ["mode"]; }
			set { this ["mode"] = value; }
		}

		[ConfigurationProperty ("chunkedCookieHandler", IsRequired = false)]
		public ChunkedCookieHandlerElement ChunkedCookieHandler {
			get { return (ChunkedCookieHandlerElement) this ["chunkedCookieHandler"]; }
			set { this ["chunkedCookieHandler"] = value; }
		}

		[ConfigurationProperty ("customCookieHandler", IsRequired = false)]
		public CustomTypeElement CustomCookieHandler {
			get { return (CustomTypeElement) this ["customCookieHandler"]; }
			set { this ["customCookieHandler"] = value; }
		}

		[ConfigurationProperty ("domain", IsRequired = false)]
		public string Domain {
			get { return (string) this ["domain"]; }
			set { this ["domain"] = value; }
		}

		[ConfigurationProperty ("hideFromScript", DefaultValue = true, IsRequired = false)]
		public bool HideFromScript {
			get { return (bool) this ["hideFromScript"]; }
			set { this ["hideFromScript"] = value; }
		}

		[ConfigurationProperty ("name", IsRequired = false)]
		public string Name {
			get { return (string) this ["name"]; }
			set { this ["name"] = value; }
		}

		[ConfigurationProperty ("path", IsRequired = false)]
		public string Path {
			get { return (string) this ["path"]; }
			set { this ["path"] = value; }
		}

		[ConfigurationProperty ("persistentSessionLifetime", DefaultValue = "0:0:0", IsRequired = false)]
		[TimeSpanValidator (MinValueString = "0:0:0", MaxValueString = "365.0:0:0")]
		public TimeSpan PersistentSessionLifetime {
			get { return (TimeSpan) this ["persistentSessionLifetime"]; }
			set { this ["persistentSessionLifetime"] = value; }
		}

		[ConfigurationProperty ("requireSsl", DefaultValue = true, IsRequired = false)]
		public bool RequireSsl {
			get { return (bool) this ["requireSsl"]; }
			set { this ["requireSsl"] = value; }
		}

		public CookieHandler GetConfiguredCookieHandler ()
		{
			CookieHandler handler;
			switch (Mode) {
			case CookieHandlerMode.Default:
			case CookieHandlerMode.Chunked:
				if (CustomCookieHandler.IsConfigured)
					throw new ConfigurationErrorsException (String.Format ("ID1027: The element 'customCookieHandler' is not allowed when the cookie handler mode is '{0}'.", Mode), ElementInformation.Source, ElementInformation.LineNumber);
				handler = new ChunkedCookieHandler (ChunkedCookieHandler.ChunkSize);
				break;
			case CookieHandlerMode.Custom:
				if (CustomCookieHandler.Type == null)
					throw new ConfigurationErrorsException ("ID1028: The cookie handler mode 'Custom' needs a customCookieHandler element.", ElementInformation.Source, ElementInformation.LineNumber);
				if (ChunkedCookieHandler.ElementInformation.IsPresent)
					throw new ConfigurationErrorsException (String.Format ("ID1027: The element 'chunkedCookieHandler' is not allowed when the cookie handler mode is '{0}'.", Mode), ElementInformation.Source, ElementInformation.LineNumber);
				try {
					handler = CustomTypeElement.Resolve<CookieHandler> (CustomCookieHandler);
				} catch (ArgumentException e) {
					throw new ConfigurationErrorsException (e.Message, e, ElementInformation.Source, ElementInformation.LineNumber);
				}
				break;
			default:
				throw new ConfigurationErrorsException (String.Format ("The cookie handler mode '{0}' is not valid.", Mode), ElementInformation.Source, ElementInformation.LineNumber);
			}

			if (!String.IsNullOrEmpty (Domain))
				handler.Domain = Domain;
			if (!String.IsNullOrEmpty (Name))
				handler.Name = Name;
			if (!String.IsNullOrEmpty (Path))
				handler.Path = Path;
			handler.HideFromClientScript = HideFromScript;
			handler.RequireSsl = RequireSsl;
			if (PersistentSessionLifetime > TimeSpan.Zero)
				handler.PersistentSessionLifetime = PersistentSessionLifetime;
			return handler;
		}
	}
}
