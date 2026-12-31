//
// WSFederationAuthenticationModule.cs: algorithms and keys of the machineKey section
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
using System.IdentityModel.Protocols.WSTrust;
using System.IdentityModel.Services.Configuration;
using System.IdentityModel.Tokens;
using System.IO;
using System.Security.Claims;
using System.Text;
using System.Web;
using System.Xml;

namespace System.IdentityModel.Services
{
	public class WSFederationAuthenticationModule : HttpModuleBase
	{
		HttpApplication application;
		string issuer;
		string realm;
		string reply;
		string requestPtr;
		string signInQueryString = String.Empty;
		string signOutQueryString = String.Empty;
		string signOutReply = String.Empty;
		XmlDictionaryReaderQuotas quotas = new XmlDictionaryReaderQuotas {
			MaxArrayLength = WsFederationConfiguration.DefaultMaxArrayLength,
			MaxStringContentLength = WsFederationConfiguration.DefaultMaxStringContentLength
		};

		public WSFederationAuthenticationModule ()
		{
		}

		public event EventHandler<SecurityTokenReceivedEventArgs> SecurityTokenReceived;
		public event EventHandler<SecurityTokenValidatedEventArgs> SecurityTokenValidated;
		public event EventHandler<SessionSecurityTokenCreatedEventArgs> SessionSecurityTokenCreated;
		public event EventHandler SignedIn;
		public event EventHandler SignedOut;
		public event EventHandler<ErrorEventArgs> SignInError;
		public event EventHandler<SigningOutEventArgs> SigningOut;
		public event EventHandler<ErrorEventArgs> SignOutError;
		public event EventHandler<RedirectingToIdentityProviderEventArgs> RedirectingToIdentityProvider;
		public event EventHandler<AuthorizationFailedEventArgs> AuthorizationFailed;

		public string AuthenticationType { get; set; }

		public string Freshness { get; set; }

		public string HomeRealm { get; set; }

		public string Issuer {
			get { return issuer; }
			set {
				CheckNotEmpty (value, "Issuer");
				issuer = CheckUri (value, "Issuer");
			}
		}

		public string Realm {
			get { return realm; }
			set {
				CheckNotEmpty (value, "Realm");
				realm = CheckUri (value, "Realm");
			}
		}

		public string Policy { get; set; }

		public string Reply {
			get { return reply; }
			set { reply = CheckUri (value, "Reply"); }
		}

		public string SignOutReply {
			get { return signOutReply; }
			set { signOutReply = value; }
		}

		public string Request { get; set; }

		public string RequestPtr {
			get { return requestPtr; }
			set { requestPtr = CheckUri (value, "RequestPtr"); }
		}

		public string Resource { get; set; }

		public bool PassiveRedirectEnabled { get; set; }

		public bool PersistentCookiesOnPassiveRedirects { get; set; }

		public bool RequireHttps { get; set; }

		public string SignInContext { get; set; }

		public string SignInQueryString {
			get { return signInQueryString; }
			set {
				if (value == null)
					throw new ArgumentNullException ("SignInQueryString");
				signInQueryString = value;
			}
		}

		public string SignOutQueryString {
			get { return signOutQueryString; }
			set {
				if (value == null)
					throw new ArgumentNullException ("SignOutQueryString");
				signOutQueryString = value;
			}
		}

		public XmlDictionaryReaderQuotas XmlDictionaryReaderQuotas {
			get { return quotas; }
			set {
				if (value == null)
					throw new ArgumentNullException ("XmlDictionaryReaderQuotas");
				quotas = value;
			}
		}

		static void CheckNotEmpty (string value, string property)
		{
			if (String.IsNullOrEmpty (value))
				throw new ArgumentException ("ID0006: The value cannot be null or empty.", property);
		}

		static string CheckUri (string value, string property)
		{
			if (!String.IsNullOrEmpty (value) && !FederationMessage.IsAbsoluteUri (value))
				throw new ArgumentException (String.Format ("ID0014: The value '{0}' is not an absolute URI.", value), property);
			return value;
		}

		static HttpRequestBase CurrentRequest {
			get { return new HttpRequestWrapper (HttpContext.Current.Request); }
		}

		static SessionAuthenticationModule SessionModule {
			get {
				var module = FederatedAuthentication.SessionAuthenticationModule;
				if (module == null)
					throw new InvalidOperationException ("The SessionAuthenticationModule is not in the HTTP modules of the application.");
				return module;
			}
		}

		public bool CanReadSignInResponse (HttpRequestBase request)
		{
			return CanReadSignInResponse (request, false);
		}

		public virtual bool CanReadSignInResponse (HttpRequestBase request, bool onPage)
		{
			if (request == null)
				throw new ArgumentNullException ("request");

			if (String.Equals (request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
				return IsSignInResponse (request);

			var cleanup = GetCleanupMessage (request);
			if (cleanup == null)
				return false;

			SignOut (true);
			string redirectUrl = GetSignOutRedirectUrl (cleanup);
			var response = HttpContext.Current.Response;
			if (!String.IsNullOrEmpty (redirectUrl)) {
				response.Redirect (redirectUrl, false);
			} else {
				byte[] image = Convert.FromBase64String ("R0lGODlhEAAQAJEAAP///yiWRv///wAAACH5BAEAAAAALAAAAAAQABAAAAIthA8RyKb/WoKU0bscvnoHoXSYAC5Q+ZCbqrDRCbrhlMrzhUKHFyG8tJH4MowCADs=");
				response.Cache.SetCacheability (HttpCacheability.NoCache);
				response.ClearContent ();
				response.ContentType = "image/gif";
				response.BinaryWrite (image);
			}
			HttpContext.Current.ApplicationInstance.CompleteRequest ();
			return false;
		}

		static SignOutCleanupRequestMessage GetCleanupMessage (HttpRequestBase request)
		{
			if (request.QueryString [WSFederationConstants.Parameters.Action] != WSFederationConstants.Actions.SignOutCleanup)
				return null;
			WSFederationMessage message;
			return WSFederationMessage.TryCreateFromUri (request.Url, out message) ? message as SignOutCleanupRequestMessage : null;
		}

		protected virtual string GetSignOutRedirectUrl (SignOutCleanupRequestMessage signOutMessage)
		{
			if (signOutMessage == null)
				throw new ArgumentNullException ("signOutMessage");
			if (String.IsNullOrEmpty (signOutMessage.Reply))
				return null;

			Uri replyUri = new Uri (signOutMessage.Reply);
			Uri issuerUri = new Uri (Issuer);
			if (!String.Equals (replyUri.GetLeftPart (UriPartial.Authority), issuerUri.GetLeftPart (UriPartial.Authority), StringComparison.OrdinalIgnoreCase))
				return Issuer;
			return signOutMessage.Reply;
		}

		protected virtual string GetReturnUrlFromResponse (HttpRequestBase request)
		{
			if (request == null)
				throw new ArgumentNullException ("request");
			var values = HttpUtility.ParseQueryString (GetSignInResponseMessage (request).Context ?? String.Empty);
			return Array.IndexOf (values.AllKeys, "ru") < 0 ? null : values ["ru"];
		}

		string GetLocalUrl (HttpRequestBase request, string url)
		{
			Uri target;
			string root = request.ApplicationPath.TrimEnd (new [] { '/' }) + "/";
			if (!Uri.TryCreate (request.Url, url, out target)
			    || (target.Scheme != Uri.UriSchemeHttp && target.Scheme != Uri.UriSchemeHttps)
			    || !String.Equals (target.Host, request.Url.Host, StringComparison.OrdinalIgnoreCase)
			    || !target.AbsolutePath.StartsWith (root, StringComparison.OrdinalIgnoreCase)
			    || target.AbsolutePath.StartsWith ("//", StringComparison.Ordinal))
				throw new FederationException (String.Format ("ID3206: The return address '{0}' is not in the web application.", url));

			target = new Uri (target.AbsoluteUri);
			string result = SessionModule.CookieHandler.MatchCookiePath (request.Url, target);
			Uri absolute;
			bool isAbsolute = url [0] != '/' && Uri.TryCreate (url, UriKind.Absolute, out absolute);
			return isAbsolute ? result : result.Substring (target.GetLeftPart (UriPartial.Authority).Length);
		}

		public virtual SecurityToken GetSecurityToken (HttpRequestBase request)
		{
			if (request == null)
				throw new ArgumentNullException ("request");
			return GetSecurityToken (GetSignInResponseMessage (request));
		}

		public virtual SecurityToken GetSecurityToken (SignInResponseMessage message)
		{
			if (message == null)
				throw new ArgumentNullException ("message");

			string xml = GetXmlTokenFromMessage (message);
			var handlers = FederationConfiguration.IdentityConfiguration.SecurityTokenHandlers;
			using (var reader = XmlDictionaryReader.CreateTextReader (Encoding.UTF8.GetBytes (xml), quotas)) {
				reader.MoveToContent ();
				if (!handlers.CanReadToken (reader))
					throw new SecurityTokenException (String.Format ("No security token handler can read the element '{0}' in the namespace '{1}'.", reader.LocalName, reader.NamespaceURI));
				return handlers.ReadToken (reader);
			}
		}

		public virtual SignInResponseMessage GetSignInResponseMessage (HttpRequestBase request)
		{
			if (request == null)
				throw new ArgumentNullException ("request");
			var message = WSFederationMessage.CreateFromFormPost (request) as SignInResponseMessage;
			if (message == null)
				throw new InvalidOperationException ("ID1052: The request is not a sign-in response.");
			return message;
		}

		public virtual string GetXmlTokenFromMessage (SignInResponseMessage message)
		{
			if (message == null)
				throw new ArgumentNullException ("message");
			string result = GetResult (message);
			using (var reader = XmlDictionaryReader.CreateTextReader (Encoding.UTF8.GetBytes (result), quotas))
				return GetXmlTokenFromMessage (message, new WSFederationSerializer (reader));
		}

		string GetResult (SignInResponseMessage message)
		{
			return String.IsNullOrEmpty (message.Result) ? GetReferencedResult (message.ResultPtr) : message.Result;
		}

		public virtual string GetXmlTokenFromMessage (SignInResponseMessage message, WSFederationSerializer federationSerializer)
		{
			if (message == null)
				throw new ArgumentNullException ("message");
			if (federationSerializer == null)
				return GetXmlTokenFromMessage (message);

			var context = new WSTrustSerializationContext (FederationConfiguration.IdentityConfiguration.SecurityTokenHandlerCollectionManager);
			var response = federationSerializer.CreateResponse (new SignInResponseMessage (message.BaseUri, GetResult (message)), context);
			if (response.RequestedSecurityToken == null || response.RequestedSecurityToken.SecurityTokenXml == null)
				throw new WSFederationMessageException ("The sign-in response does not contain a security token.");
			return response.RequestedSecurityToken.SecurityTokenXml.OuterXml;
		}

		public virtual bool IsSignInResponse (HttpRequestBase request)
		{
			if (request == null)
				throw new ArgumentNullException ("request");
			var form = request.Unvalidated.Form;
			return form != null
				&& form [WSFederationConstants.Parameters.Action] == WSFederationConstants.Actions.SignIn
				&& (!String.IsNullOrEmpty (form [WSFederationConstants.Parameters.Result]) || !String.IsNullOrEmpty (form [WSFederationConstants.Parameters.ResultPtr]));
		}

		protected virtual string GetReferencedResult (string resultPtr)
		{
			throw new NotSupportedException ("ID3210: The parameter 'wresultptr' is not supported. Override GetReferencedResult to support it.");
		}

		protected virtual string GetSessionTokenContext ()
		{
			return "(" + typeof (WSFederationAuthenticationModule).Name + ")" + GetFederationPassiveSignOutUrl (Issuer, SignOutReply, SignOutQueryString);
		}

		public void VerifyProperties ()
		{
			if (String.IsNullOrEmpty (Issuer))
				throw new InvalidOperationException ("ID1047: The Issuer property is not set.");
			if (String.IsNullOrEmpty (Realm))
				throw new InvalidOperationException ("ID1048: The Realm property is not set.");
			if (!RequireHttps)
				return;
			if (!IsHttps (Issuer))
				throw new InvalidOperationException ("ID1056: The Issuer property must be an HTTPS address when RequireHttps is true.");
			if (!String.IsNullOrEmpty (Reply) && !IsHttps (Reply))
				throw new InvalidOperationException ("ID1057: The Reply property must be an HTTPS address when RequireHttps is true.");
		}

		static bool IsHttps (string url)
		{
			return new Uri (url).Scheme == Uri.UriSchemeHttps;
		}

		public override void Dispose ()
		{
			base.Dispose ();
			if (application != null) {
				application.AuthenticateRequest -= OnAuthenticateRequest;
				application.EndRequest -= OnEndRequest;
				application.PostAuthenticateRequest -= OnPostAuthenticateRequest;
				application = null;
			}
		}

		protected override void InitializeModule (HttpApplication context)
		{
			if (context == null)
				throw new ArgumentNullException ("context");
			application = context;
			context.AuthenticateRequest += OnAuthenticateRequest;
			context.EndRequest += OnEndRequest;
			context.PostAuthenticateRequest += OnPostAuthenticateRequest;
		}

		protected override void InitializePropertiesFromConfiguration ()
		{
			var configuration = FederationConfiguration.WsFederationConfiguration;
			if (configuration == null)
				return;
			AuthenticationType = configuration.AuthenticationType;
			Freshness = configuration.Freshness;
			HomeRealm = configuration.HomeRealm;
			Issuer = configuration.Issuer;
			Policy = configuration.Policy;
			Realm = configuration.Realm;
			Reply = configuration.Reply;
			Request = configuration.Request;
			RequestPtr = configuration.RequestPtr;
			Resource = configuration.Resource;
			SignInQueryString = configuration.SignInQueryString ?? String.Empty;
			SignOutQueryString = configuration.SignOutQueryString ?? String.Empty;
			SignOutReply = configuration.SignOutReply;
			PassiveRedirectEnabled = configuration.PassiveRedirectEnabled;
			PersistentCookiesOnPassiveRedirects = configuration.PersistentCookiesOnPassiveRedirects;
			RequireHttps = configuration.RequireHttps;
			XmlDictionaryReaderQuotas = configuration.XmlDictionaryReaderQuotas;
		}

		protected virtual void OnAuthenticateRequest (object sender, EventArgs args)
		{
			var request = CurrentRequest;
			if (!CanReadSignInResponse (request))
				return;

			try {
				SignInWithResponse (request);
			} catch (Exception e) {
				var error = new ErrorEventArgs (e);
				OnSignInError (error);
				if (!error.Cancel)
					throw;
			}
		}

		void SignInWithResponse (HttpRequestBase request)
		{
			var received = new SecurityTokenReceivedEventArgs (GetSecurityToken (request), SignInContext);
			OnSecurityTokenReceived (received);
			if (received.Cancel)
				return;

			var identityConfiguration = FederationConfiguration.IdentityConfiguration;
			var principal = new ClaimsPrincipal (identityConfiguration.SecurityTokenHandlers.ValidateToken (received.SecurityToken));
			if (identityConfiguration.ClaimsAuthenticationManager != null)
				principal = identityConfiguration.ClaimsAuthenticationManager.Authenticate (request.RawUrl, principal);
			var validated = new SecurityTokenValidatedEventArgs (principal);
			OnSecurityTokenValidated (validated);
			if (validated.Cancel)
				return;

			DateTime validFrom = DateTime.UtcNow;
			DateTime validTo = validFrom + SessionSecurityTokenHandler.DefaultTokenLifetime;
			var handler = identityConfiguration.SecurityTokenHandlers [typeof (SessionSecurityToken)] as SessionSecurityTokenHandler;
			if (handler != null)
				validTo = validFrom + handler.TokenLifetime;
			if (received.SecurityToken.ValidTo < validTo)
				validTo = received.SecurityToken.ValidTo;

			var token = SessionModule.CreateSessionSecurityToken (validated.ClaimsPrincipal, GetSessionTokenContext (), validFrom, validTo, PersistentCookiesOnPassiveRedirects);
			SetPrincipalAndWriteSessionToken (token, true);
			OnSignedIn (EventArgs.Empty);

			string returnUrl = GetReturnUrlFromResponse (request);
			if (String.IsNullOrEmpty (returnUrl))
				return;
			HttpContext.Current.Response.Redirect (GetLocalUrl (request, returnUrl), false);
			HttpContext.Current.ApplicationInstance.CompleteRequest ();
		}

		public void SetPrincipalAndWriteSessionToken (SessionSecurityToken sessionToken, bool isSession)
		{
			if (sessionToken == null)
				throw new ArgumentNullException ("sessionToken");
			var args = new SessionSecurityTokenCreatedEventArgs (sessionToken) { WriteSessionCookie = isSession };
			OnSessionSecurityTokenCreated (args);
			SessionModule.AuthenticateSessionSecurityToken (args.SessionToken, args.WriteSessionCookie);
		}

		protected virtual void OnEndRequest (object sender, EventArgs args)
		{
			if (!PassiveRedirectEnabled)
				return;
			var context = HttpContext.Current;
			if (context.Response.StatusCode != 401)
				return;

			bool authenticated = context.User != null && context.User.Identity != null && context.User.Identity.IsAuthenticated;
			var failed = new AuthorizationFailedEventArgs { RedirectToIdentityProvider = !authenticated };
			OnAuthorizationFailed (failed);
			if (!failed.RedirectToIdentityProvider)
				return;
			VerifyProperties ();
			RedirectToIdentityProvider ("passive", context.Request.RawUrl, PersistentCookiesOnPassiveRedirects);
		}

		protected virtual void OnPostAuthenticateRequest (object sender, EventArgs e)
		{
		}

		public virtual void RedirectToIdentityProvider (string uniqueId, string returnUrl, bool persist)
		{
			VerifyProperties ();
			var context = HttpContext.Current;
			if (context == null)
				throw new InvalidOperationException ("There is no current HTTP context.");
			var args = new RedirectingToIdentityProviderEventArgs (CreateSignInRequest (uniqueId, returnUrl, persist));
			OnRedirectingToIdentityProvider (args);
			if (args.Cancel)
				return;
			context.Response.Redirect (args.SignInRequestMessage.RequestUrl, false);
			context.ApplicationInstance.CompleteRequest ();
		}

		public virtual void SignIn (string ControlId)
		{
			RedirectToIdentityProvider (ControlId, HttpContext.Current.Request.RawUrl, PersistentCookiesOnPassiveRedirects);
		}

		public SignInRequestMessage CreateSignInRequest (string uniqueId, string returnUrl, bool rememberMeSet)
		{
			if (String.IsNullOrEmpty (Issuer))
				throw new InvalidOperationException ("ID5002: The Issuer property is not set.");
			var message = new SignInRequestMessage (new Uri (Issuer), Realm);
			message.Freshness = Freshness;
			message.Context = "rm=" + (rememberMeSet ? "1" : "0")
				+ "&id=" + HttpUtility.UrlEncode (uniqueId)
				+ (String.IsNullOrEmpty (SignInContext) ? String.Empty : "&cx=" + HttpUtility.UrlEncode (SignInContext))
				+ (String.IsNullOrEmpty (returnUrl) ? String.Empty : "&ru=" + HttpUtility.UrlEncode (returnUrl));
			message.CurrentTime = DateTime.UtcNow.ToString ("s", CultureInfo.InvariantCulture) + "Z";
			message.AuthenticationType = AuthenticationType;
			message.HomeRealm = HomeRealm;
			message.Policy = Policy;
			message.Reply = Reply;
			message.Resource = Resource;
			message.Request = Request;
			message.RequestPtr = RequestPtr;
			var parameters = HttpUtility.ParseQueryString (SignInQueryString);
			foreach (string name in parameters)
				if (!message.Parameters.ContainsKey (name))
					message.Parameters.Add (name, parameters [name]);
			return message;
		}

		public virtual void SignOut ()
		{
			SignOut (HttpContext.Current.Request.Url.AbsoluteUri);
		}

		public virtual void SignOut (string redirectUrl)
		{
			SignOut (redirectUrl, false);
		}

		public virtual void SignOut (string redirectUrl, bool initiateSignoutCleanup)
		{
			if (initiateSignoutCleanup)
				throw new NotSupportedException ("ID3277: The value true of 'initiateSignoutCleanup' is not supported. Call FederatedSignOut to sign out of the identity provider.");
			SignOut (false);
			HttpContext.Current.Response.Redirect (redirectUrl, false);
			HttpContext.Current.ApplicationInstance.CompleteRequest ();
		}

		public virtual void SignOut (bool isIPRequest)
		{
			try {
				OnSigningOut (isIPRequest ? SigningOutEventArgs.IPInitiated : SigningOutEventArgs.RPInitiated);
				SessionModule.DeleteSessionTokenCookie ();
				OnSignedOut (EventArgs.Empty);
			} catch (Exception e) {
				var args = new ErrorEventArgs (e);
				OnSignOutError (args);
				if (!args.Cancel)
					throw;
			}
		}

		public static void FederatedSignOut (Uri signOutUrl, Uri replyUrl)
		{
			if (signOutUrl == null)
				throw new InvalidOperationException ("ID3272: The sign-out address is not set.");
			SessionModule.DeleteSessionTokenCookie ();
			HttpContext.Current.Response.Redirect (replyUrl == null ? signOutUrl.AbsoluteUri : GetFederationPassiveSignOutUrl (signOutUrl.AbsoluteUri, replyUrl.AbsoluteUri, null));
		}

		public static string GetFederationPassiveSignOutUrl (string issuer, string signOutReply, string signOutQueryString)
		{
			if (String.IsNullOrEmpty (issuer))
				throw new ArgumentException ("ID0006: The issuer cannot be null or empty.", "issuer");
			var message = new SignOutRequestMessage (new Uri (issuer));
			if (!String.IsNullOrEmpty (signOutReply))
				message.Reply = signOutReply;
			if (!String.IsNullOrEmpty (signOutQueryString)) {
				var parameters = HttpUtility.ParseQueryString (signOutQueryString);
				foreach (string name in parameters)
					message.Parameters.Add (name, parameters [name]);
			}
			return message.WriteQueryString ();
		}

		void OnSecurityTokenReceived (SecurityTokenReceivedEventArgs args)
		{
			var handler = SecurityTokenReceived;
			if (handler != null)
				handler (this, args);
		}

		void OnSecurityTokenValidated (SecurityTokenValidatedEventArgs args)
		{
			var handler = SecurityTokenValidated;
			if (handler != null)
				handler (this, args);
		}

		protected virtual void OnSessionSecurityTokenCreated (SessionSecurityTokenCreatedEventArgs args)
		{
			var handler = SessionSecurityTokenCreated;
			if (handler != null)
				handler (this, args);
		}

		protected virtual void OnSignedIn (EventArgs args)
		{
			var handler = SignedIn;
			if (handler != null)
				handler (this, args);
		}

		protected virtual void OnSignedOut (EventArgs args)
		{
			var handler = SignedOut;
			if (handler != null)
				handler (this, args);
		}

		protected virtual void OnSignInError (ErrorEventArgs args)
		{
			var handler = SignInError;
			if (handler != null)
				handler (this, args);
		}

		protected virtual void OnSigningOut (SigningOutEventArgs args)
		{
			var handler = SigningOut;
			if (handler != null)
				handler (this, args);
		}

		protected virtual void OnSignOutError (ErrorEventArgs args)
		{
			var handler = SignOutError;
			if (handler != null)
				handler (this, args);
		}

		protected virtual void OnRedirectingToIdentityProvider (RedirectingToIdentityProviderEventArgs e)
		{
			var handler = RedirectingToIdentityProvider;
			if (handler != null)
				handler (this, e);
		}

		protected virtual void OnAuthorizationFailed (AuthorizationFailedEventArgs e)
		{
			var handler = AuthorizationFailed;
			if (handler != null)
				handler (this, e);
		}
	}
}
