//
// ChunkedCookieHandler.cs: algorithms and keys of the machineKey section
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
using System.Globalization;
using System.Text;
using System.Web;

namespace System.IdentityModel.Services
{
	public sealed class ChunkedCookieHandler : CookieHandler
	{
		public const int DefaultChunkSize = 2000;
		public const int MinimumChunkSize = 1000;

		readonly int chunkSize;

		public ChunkedCookieHandler () : this (DefaultChunkSize)
		{
		}

		public ChunkedCookieHandler (int chunkSize)
		{
			if (chunkSize < MinimumChunkSize)
				throw new ArgumentOutOfRangeException ("chunkSize", String.Format ("ID1016: The chunk size must be at least {0}.", MinimumChunkSize));
			this.chunkSize = chunkSize;
		}

		public int ChunkSize {
			get { return chunkSize; }
		}

		static string GetChunkName (string name, int index)
		{
			return index == 0 ? name : name + index.ToString (CultureInfo.InvariantCulture);
		}

		static IEnumerable<HttpCookie> GetChunks (string name, HttpCookieCollection cookies)
		{
			for (int i = 0; ; i++) {
				string chunkName = GetChunkName (name, i);
				if (Array.FindIndex (cookies.AllKeys, key => String.Equals (key, chunkName, StringComparison.OrdinalIgnoreCase)) < 0)
					yield break;
				yield return cookies [chunkName];
			}
		}

		static void DeleteChunk (string name, string path, string domain, HttpContext context)
		{
			var cookie = new HttpCookie (name, null);
			cookie.Path = path;
			cookie.Domain = domain;
			cookie.Expires = DateTime.UtcNow.AddDays (-1);
			context.Response.Cookies.Set (cookie);
		}

		protected override void DeleteCore (string name, string path, string domain, HttpContext context)
		{
			if (context == null)
				throw new ArgumentNullException ("context");
			foreach (HttpCookie cookie in GetChunks (name, context.Request.Cookies))
				DeleteChunk (cookie.Name, path, domain, context);
		}

		protected override byte[] ReadCore (string name, HttpContext context)
		{
			if (context == null)
				throw new ArgumentNullException ("context");
			var builder = new StringBuilder ();
			bool found = false;
			foreach (HttpCookie cookie in GetChunks (name, context.Request.Cookies)) {
				builder.Append (cookie.Value);
				found = true;
			}
			return found ? Convert.FromBase64String (builder.ToString ()) : null;
		}

		protected override void WriteCore (byte[] value, string name, string path, string domain, DateTime expirationTime, bool secure, bool httpOnly, HttpContext context)
		{
			if (context == null)
				throw new ArgumentNullException ("context");
			string text = Convert.ToBase64String (value);
			int count = 0;
			for (int offset = 0; offset < text.Length; offset += chunkSize) {
				var cookie = new HttpCookie (GetChunkName (name, count++), text.Substring (offset, Math.Min (chunkSize, text.Length - offset)));
				cookie.Path = path;
				cookie.Domain = domain;
				cookie.Secure = secure;
				cookie.HttpOnly = httpOnly;
				if (expirationTime != DateTime.MinValue)
					cookie.Expires = expirationTime;
				context.Response.Cookies.Set (cookie);
			}

			foreach (HttpCookie cookie in GetChunks (name + count.ToString (CultureInfo.InvariantCulture), context.Request.Cookies)) {
				DeleteChunk (cookie.Name, path, domain, context);
				break;
			}
		}
	}
}
