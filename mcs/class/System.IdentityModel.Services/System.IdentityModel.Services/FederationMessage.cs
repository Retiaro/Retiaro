//
// FederationMessage.cs: algorithms and keys of the machineKey section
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
using System.Collections.Specialized;
using System.IO;
using System.Text;
using System.Web;

namespace System.IdentityModel.Services
{
	public abstract class FederationMessage
	{
		readonly Dictionary<string, string> parameters = new Dictionary<string, string> ();
		Uri baseUri;

		protected FederationMessage (Uri baseUrl)
		{
			if (baseUrl == null)
				throw new ArgumentNullException ("baseUrl");
			BaseUri = baseUrl;
		}

		public IDictionary<string, string> Parameters {
			get { return parameters; }
		}

		public Uri BaseUri {
			get { return baseUri; }
			set {
				if (value == null)
					throw new ArgumentNullException ("value");
				if (!value.IsAbsoluteUri)
					throw new InvalidOperationException (String.Format ("The base URL '{0}' is not an absolute URI.", value));
				baseUri = value;
			}
		}

		internal static bool IsAbsoluteUri (string uri)
		{
			Uri result;
			return Uri.TryCreate (uri, UriKind.Absolute, out result);
		}

		protected virtual void Validate ()
		{
			if (baseUri == null)
				throw new WSFederationMessageException ("The message has no base URL.");
		}

		public abstract void Write (TextWriter writer);

		public static NameValueCollection ParseQueryString (Uri data)
		{
			if (data == null)
				throw new ArgumentNullException ("data");
			return HttpUtility.ParseQueryString (data.Query);
		}

		public string GetParameter (string parameter)
		{
			CheckName (parameter);
			string value;
			parameters.TryGetValue (parameter, out value);
			return value;
		}

		public void SetParameter (string parameter, string value)
		{
			CheckName (parameter);
			CheckValue (value);
			parameters [parameter] = value;
		}

		public void SetUriParameter (string parameter, string value)
		{
			CheckName (parameter);
			CheckValue (value);
			if (!IsAbsoluteUri (value))
				throw new ArgumentException (String.Format ("ID0013: The value '{0}' is not an absolute URI.", value), "value");
			SetParameter (parameter, value);
		}

		internal void SetOptionalParameter (string parameter, string value)
		{
			if (String.IsNullOrEmpty (value))
				RemoveParameter (parameter);
			else
				SetParameter (parameter, value);
		}

		internal void SetOptionalUriParameter (string parameter, string value)
		{
			if (String.IsNullOrEmpty (value))
				RemoveParameter (parameter);
			else
				SetUriParameter (parameter, value);
		}

		public void RemoveParameter (string parameter)
		{
			CheckName (parameter);
			parameters.Remove (parameter);
		}

		static void CheckName (string parameter)
		{
			if (String.IsNullOrEmpty (parameter))
				throw new ArgumentException ("ID0006: The parameter name cannot be null or empty.", "parameter");
		}

		static void CheckValue (string value)
		{
			if (String.IsNullOrEmpty (value))
				throw new ArgumentException ("ID0006: The value cannot be null or empty.", "value");
		}

		public static Uri GetBaseUrl (Uri uri)
		{
			if (uri == null)
				throw new ArgumentNullException ("uri");
			return new Uri (uri.GetLeftPart (UriPartial.Path));
		}

		public virtual string WriteQueryString ()
		{
			var builder = new StringBuilder (baseUri.AbsoluteUri);
			builder.Append ("?");
			bool first = true;
			foreach (var parameter in parameters) {
				if (!first)
					builder.Append ("&");
				first = false;
				builder.Append (HttpUtility.UrlEncode (parameter.Key));
				builder.Append ("=");
				builder.Append (HttpUtility.UrlEncode (parameter.Value));
			}
			return builder.ToString ();
		}

		public virtual string WriteFormPost ()
		{
			var builder = new StringBuilder ();
			builder.AppendFormat ("<html><head><title>{0}</title></head><body><form method=\"POST\" name=\"hiddenform\" action=\"{1}\">",
				"Working...", HttpUtility.HtmlAttributeEncode (baseUri.AbsoluteUri));
			foreach (var parameter in parameters)
				builder.AppendFormat ("<input type=\"hidden\" name=\"{0}\" value=\"{1}\" />",
					HttpUtility.HtmlAttributeEncode (parameter.Key), HttpUtility.HtmlAttributeEncode (parameter.Value));
			builder.Append ("<noscript><p>Script is disabled. Click Submit to continue.</p><input type=\"submit\" value=\"Submit\" /></noscript>");
			builder.Append ("</form><script language=\"javascript\">window.setTimeout('document.forms[0].submit()', 0);</script></body></html>");
			return builder.ToString ();
		}
	}
}
