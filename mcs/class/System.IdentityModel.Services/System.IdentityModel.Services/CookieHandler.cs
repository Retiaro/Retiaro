//
// CookieHandler.cs: algorithms and keys of the machineKey section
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
using System.Web;

namespace System.IdentityModel.Services
{
	public abstract class CookieHandler
	{
		const string DefaultName = "FedAuth";

		string domain;
		string name = DefaultName;
		string path = GetDefaultPath ();
		bool hideFromClientScript = true;
		bool requireSsl = true;
		TimeSpan? persistentSessionLifetime;

		protected CookieHandler ()
		{
		}

		static string GetDefaultPath ()
		{
			string path = HttpRuntime.AppDomainAppVirtualPath;
			if (String.IsNullOrEmpty (path))
				return "/";
			return path.EndsWith ("/", StringComparison.Ordinal) ? path : path + "/";
		}

		public virtual string Domain {
			get { return domain; }
			set { domain = value; }
		}

		public virtual bool HideFromClientScript {
			get { return hideFromClientScript; }
			set { hideFromClientScript = value; }
		}

		public virtual string Name {
			get { return name; }
			set {
				if (String.IsNullOrEmpty (value))
					throw new ArgumentException ("The cookie name cannot be null or empty.", "value");
				name = value;
			}
		}

		public virtual string Path {
			get { return path; }
			set {
				if (String.IsNullOrEmpty (value))
					throw new ArgumentException ("The cookie path cannot be null or empty.", "value");
				path = value;
			}
		}

		public virtual TimeSpan? PersistentSessionLifetime {
			get { return persistentSessionLifetime; }
			set {
				if (value < TimeSpan.Zero)
					throw new ArgumentOutOfRangeException ("value", "The lifetime cannot be negative.");
				persistentSessionLifetime = value;
			}
		}

		public virtual bool RequireSsl {
			get { return requireSsl; }
			set { requireSsl = value; }
		}

		public void Delete ()
		{
			Delete (Name);
		}

		public void Delete (string name)
		{
			Delete (name, Path, Domain, HttpContext.Current);
		}

		public void Delete (HttpContext context)
		{
			Delete (Name, context);
		}

		public void Delete (string name, HttpContext context)
		{
			Delete (name, Path, Domain, context);
		}

		public void Delete (string name, string path, string domain, HttpContext context)
		{
			if (String.IsNullOrEmpty (name))
				throw new ArgumentNullException ("name");
			DeleteCore (name, path, domain, context);
		}

		protected abstract void DeleteCore (string name, string path, string domain, HttpContext context);

		public byte[] Read ()
		{
			return Read (Name);
		}

		public byte[] Read (string name)
		{
			return Read (name, HttpContext.Current);
		}

		public byte[] Read (HttpContext context)
		{
			return Read (Name, context);
		}

		public byte[] Read (string name, HttpContext context)
		{
			if (String.IsNullOrEmpty (name))
				throw new ArgumentException ("ID0006: The cookie name cannot be null or empty.", "name");
			return ReadCore (name, context);
		}

		protected abstract byte[] ReadCore (string name, HttpContext context);

		public void Write (byte[] value, bool isPersistent, DateTime tokenExpirationTime)
		{
			DateTime expiration = DateTime.MinValue;
			if (isPersistent) {
				if (PersistentSessionLifetime.HasValue)
					expiration = DateTime.UtcNow + PersistentSessionLifetime.Value;
				else
					expiration = tokenExpirationTime;
			}
			Write (value, Name, expiration);
		}

		public void Write (byte[] value, string name, DateTime expirationTime)
		{
			Write (value, name, expirationTime, HttpContext.Current);
		}

		public void Write (byte[] value, string name, DateTime expirationTime, HttpContext context)
		{
			Write (value, name, Path, Domain, expirationTime, RequireSsl, HideFromClientScript, context);
		}

		public void Write (byte[] value, string name, string path, string domain, DateTime expirationTime, bool requiresSsl, bool hideFromClientScript, HttpContext context)
		{
			if (value == null || value.Length == 0)
				throw new ArgumentNullException ("value");
			if (String.IsNullOrEmpty (name))
				throw new ArgumentException ("ID0006: The cookie name cannot be null or empty.", "name");
			WriteCore (value, name, path, domain, expirationTime, requiresSsl, hideFromClientScript, context);
		}

		protected abstract void WriteCore (byte[] value, string name, string path, string domain, DateTime expirationTime, bool secure, bool httpOnly, HttpContext context);

		public virtual string MatchCookiePath (Uri baseUri, Uri targetUri)
		{
			if (targetUri == null)
				throw new ArgumentNullException ("targetUri");

			string target = targetUri.OriginalString;
			if (!String.IsNullOrEmpty (Domain)) {
				var hostUri = targetUri.IsAbsoluteUri ? targetUri : baseUri;
				if (!String.Equals (hostUri.Host, Domain, StringComparison.OrdinalIgnoreCase)
				    && !hostUri.Host.EndsWith ("." + Domain.TrimStart (new [] { '.' }), StringComparison.OrdinalIgnoreCase))
					return target;
			}

			int start = targetUri.IsAbsoluteUri ? targetUri.GetLeftPart (UriPartial.Authority).Length : 0;
			string absolute = targetUri.IsAbsoluteUri ? targetUri.AbsoluteUri : target;
			string cookiePath = Path.EndsWith ("/", StringComparison.Ordinal) ? Path : Path + "/";
			if (String.Compare (absolute, start, cookiePath, 0, cookiePath.Length, StringComparison.OrdinalIgnoreCase) != 0)
				return target;
			return absolute.Substring (0, start) + cookiePath + absolute.Substring (start + cookiePath.Length);
		}
	}
}
