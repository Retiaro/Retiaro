//
// SessionSecurityTokenResolver.cs: algorithms and keys of the machineKey section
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
using System.IdentityModel.Configuration;
using System.IdentityModel.Selectors;
using System.IdentityModel.Tokens;
using System.ServiceModel.Security;
using System.Xml;

namespace System.IdentityModel.Services
{
	public class SessionSecurityTokenResolver : SecurityTokenResolver
	{
		readonly SessionSecurityTokenCache tokenCache;
		readonly string endpointId;

		public SessionSecurityTokenResolver (SessionSecurityTokenCache tokenCache, string endpointId)
		{
			if (tokenCache == null)
				throw new ArgumentNullException ("tokenCache");
			if (endpointId == null)
				throw new ArgumentNullException ("endpointId");
			this.tokenCache = tokenCache;
			this.endpointId = endpointId;
		}

		protected override bool TryResolveSecurityKeyCore (SecurityKeyIdentifierClause keyIdentifierClause, out SecurityKey key)
		{
			SecurityToken token;
			key = null;
			if (!TryResolveTokenCore (keyIdentifierClause, out token))
				return false;
			key = token.SecurityKeys [0];
			return true;
		}

		protected override bool TryResolveTokenCore (SecurityKeyIdentifier keyIdentifier, out SecurityToken token)
		{
			if (keyIdentifier == null)
				throw new ArgumentNullException ("keyIdentifier");
			foreach (SecurityKeyIdentifierClause clause in keyIdentifier)
				if (TryResolveTokenCore (clause, out token))
					return true;
			token = null;
			return false;
		}

		protected override bool TryResolveTokenCore (SecurityKeyIdentifierClause keyIdentifierClause, out SecurityToken token)
		{
			if (keyIdentifierClause == null)
				throw new ArgumentNullException ("keyIdentifierClause");
			token = null;
			var clause = keyIdentifierClause as SecurityContextKeyIdentifierClause;
			if (clause != null)
				token = tokenCache.Get (new SessionSecurityTokenCacheKey (endpointId, clause.ContextId, clause.Generation));
			return token != null;
		}
	}
}
