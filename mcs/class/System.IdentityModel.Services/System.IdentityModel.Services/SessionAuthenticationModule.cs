//
// SessionAuthenticationModule.cs: algorithms and keys of the machineKey section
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
using System.Collections.ObjectModel;
using System.IdentityModel.Tokens;
using System.Security.Claims;
using System.Threading;
using System.Web;

namespace System.IdentityModel.Services
{
	public class SessionAuthenticationModule : HttpModuleBase
	{
		const string ContextTokenKey = "System.IdentityModel.Services.SessionSecurityToken";

		HttpApplication application;
		CookieHandler cookieHandler = new ChunkedCookieHandler ();

		public SessionAuthenticationModule ()
		{
		}

		public event EventHandler<SessionSecurityTokenCreatedEventArgs> SessionSecurityTokenCreated;
		public event EventHandler<SessionSecurityTokenReceivedEventArgs> SessionSecurityTokenReceived;
		public event EventHandler<SigningOutEventArgs> SigningOut;
		public event EventHandler SignedOut;
		public event EventHandler<ErrorEventArgs> SignOutError;

		public CookieHandler CookieHandler {
			get { return cookieHandler; }
			set { cookieHandler = value; }
		}

		public bool IsReferenceMode { get; set; }

		public virtual SessionSecurityToken ContextSessionSecurityToken {
			get { return (SessionSecurityToken) HttpContext.Current.Items [ContextTokenKey]; }
			internal set { HttpContext.Current.Items [ContextTokenKey] = value; }
		}

		string EndpointId {
			get { return CookieHandler.Path; }
		}

		SessionSecurityTokenHandler TokenHandler {
			get {
				var handler = FederationConfiguration.IdentityConfiguration.SecurityTokenHandlers [typeof (SessionSecurityToken)] as SessionSecurityTokenHandler;
				if (handler == null)
					throw new InvalidOperationException ("The security token handlers do not contain a SessionSecurityTokenHandler.");
				return handler;
			}
		}

		public virtual void AuthenticateSessionSecurityToken (SessionSecurityToken sessionToken, bool writeCookie)
		{
			SetPrincipalFromSessionToken (sessionToken);
			if (writeCookie)
				WriteSessionTokenToCookie (sessionToken);
		}

		public bool ContainsSessionTokenCookie (HttpCookieCollection httpCookieCollection)
		{
			if (httpCookieCollection == null)
				throw new ArgumentNullException ("httpCookieCollection");
			return Array.IndexOf (httpCookieCollection.AllKeys, CookieHandler.Name) >= 0;
		}

		public void DeleteSessionTokenCookie ()
		{
			CookieHandler.Delete ();
			var token = ContextSessionSecurityToken;
			if (token != null && token.IsReferenceMode)
				TokenHandler.Configuration.Caches.SessionSecurityTokenCache.RemoveAll (EndpointId, token.ContextId);
		}

		public override void Dispose ()
		{
			base.Dispose ();
			if (application != null) {
				application.AuthenticateRequest -= OnAuthenticateRequest;
				application.PostAuthenticateRequest -= OnPostAuthenticateRequest;
				application = null;
			}
		}

		protected override void InitializeModule (HttpApplication context)
		{
			if (context == null)
				return;
			application = context;
			context.AuthenticateRequest += OnAuthenticateRequest;
			context.PostAuthenticateRequest += OnPostAuthenticateRequest;
		}

		protected override void InitializePropertiesFromConfiguration ()
		{
			var handler = FederationConfiguration.CookieHandler;
			if (handler != null)
				CookieHandler = handler;
		}

		protected virtual void OnAuthenticateRequest (object sender, EventArgs eventArgs)
		{
			SessionSecurityToken token;
			if (!TryReadSessionTokenFromCookie (out token))
				return;

			var args = new SessionSecurityTokenReceivedEventArgs (token);
			OnSessionSecurityTokenReceived (args);
			if (args.Cancel)
				return;

			token = args.SessionToken;
			bool writeCookie = args.ReissueCookie;
			if (writeCookie) {
				var created = new SessionSecurityTokenCreatedEventArgs (token) { WriteSessionCookie = true };
				OnSessionSecurityTokenCreated (created);
				token = created.SessionToken;
				writeCookie = created.WriteSessionCookie;
			}

			try {
				AuthenticateSessionSecurityToken (token, writeCookie);
			} catch (FederatedAuthenticationSessionEndingException) {
				SignOut ();
			}
		}

		protected virtual void OnPostAuthenticateRequest (object sender, EventArgs e)
		{
		}

		static void SetPrincipal (ClaimsPrincipal principal)
		{
			HttpContext.Current.User = principal;
			Thread.CurrentPrincipal = principal;
		}

		public virtual void SignOut ()
		{
			try {
				OnSigningOut (SigningOutEventArgs.RPInitiated);
				DeleteSessionTokenCookie ();
				OnSignedOut (EventArgs.Empty);
			} catch (Exception e) {
				var args = new ErrorEventArgs (e);
				OnSignOutError (args);
				if (!args.Cancel)
					throw;
			}
		}

		protected virtual void OnSessionSecurityTokenCreated (SessionSecurityTokenCreatedEventArgs args)
		{
			var handler = SessionSecurityTokenCreated;
			if (handler != null)
				handler (this, args);
		}

		protected virtual void OnSessionSecurityTokenReceived (SessionSecurityTokenReceivedEventArgs args)
		{
			var handler = SessionSecurityTokenReceived;
			if (handler != null)
				handler (this, args);
		}

		protected virtual void OnSignedOut (EventArgs e)
		{
			var handler = SignedOut;
			if (handler != null)
				handler (this, e);
		}

		protected virtual void OnSigningOut (SigningOutEventArgs e)
		{
			var handler = SigningOut;
			if (handler != null)
				handler (this, e);
		}

		protected virtual void OnSignOutError (ErrorEventArgs e)
		{
			var handler = SignOutError;
			if (handler != null)
				handler (this, e);
		}

		public SessionSecurityToken CreateSessionSecurityToken (ClaimsPrincipal principal, string context, DateTime validFrom, DateTime validTo, bool isPersistent)
		{
			var token = TokenHandler.CreateSessionSecurityToken (principal, context, EndpointId, validFrom, validTo);
			token.IsPersistent = isPersistent;
			token.IsReferenceMode = IsReferenceMode;
			return token;
		}

		public SessionSecurityToken ReadSessionTokenFromCookie (byte[] sessionCookie)
		{
			var handler = TokenHandler;
			var resolver = new SessionSecurityTokenResolver (handler.Configuration.Caches.SessionSecurityTokenCache, EndpointId);
			return (SessionSecurityToken) handler.ReadToken (sessionCookie, resolver);
		}

		public bool TryReadSessionTokenFromCookie (out SessionSecurityToken sessionToken)
		{
			sessionToken = null;
			byte[] cookie = CookieHandler.Read ();
			if (cookie == null)
				return false;
			sessionToken = ReadSessionTokenFromCookie (cookie);
			return sessionToken != null;
		}

		protected virtual void SetPrincipalFromSessionToken (SessionSecurityToken sessionSecurityToken)
		{
			SetPrincipal (new ClaimsPrincipal (ValidateSessionToken (sessionSecurityToken)));
			ContextSessionSecurityToken = sessionSecurityToken;
		}

		protected ReadOnlyCollection<ClaimsIdentity> ValidateSessionToken (SessionSecurityToken sessionSecurityToken)
		{
			try {
				return TokenHandler.ValidateToken (sessionSecurityToken, EndpointId);
			} catch (SecurityTokenExpiredException e) {
				throw new FederatedSessionExpiredException (DateTime.UtcNow, sessionSecurityToken.ValidTo, e);
			} catch (SecurityTokenNotYetValidException e) {
				throw new FederationException ("ID1071: The session token is not yet valid.", e);
			}
		}

		public void WriteSessionTokenToCookie (SessionSecurityToken sessionToken)
		{
			if (sessionToken == null)
				throw new ArgumentNullException ("sessionToken");
			var handler = TokenHandler;
			if (sessionToken.IsReferenceMode) {
				var key = new SessionSecurityTokenCacheKey (EndpointId, sessionToken.ContextId, sessionToken.KeyGeneration);
				handler.Configuration.Caches.SessionSecurityTokenCache.AddOrUpdate (key, sessionToken, sessionToken.KeyExpirationTime);
			}
			CookieHandler.Write (handler.WriteToken (sessionToken), sessionToken.IsPersistent, sessionToken.ValidTo);
		}
	}
}
