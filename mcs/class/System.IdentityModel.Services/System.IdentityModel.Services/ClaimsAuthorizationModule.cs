//
// ClaimsAuthorizationModule.cs: algorithms and keys of the machineKey section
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
using System.Security.Claims;
using System.Web;

namespace System.IdentityModel.Services
{
	public class ClaimsAuthorizationModule : HttpModuleBase
	{
		ClaimsAuthorizationManager claimsAuthorizationManager;
		HttpApplication application;

		public ClaimsAuthorizationModule ()
		{
		}

		public ClaimsAuthorizationManager ClaimsAuthorizationManager {
			get { return claimsAuthorizationManager; }
			set {
				if (value == null)
					throw new ArgumentNullException ("ClaimsAuthorizationManager");
				claimsAuthorizationManager = value;
			}
		}

		protected virtual bool Authorize ()
		{
			if (claimsAuthorizationManager == null)
				return true;

			var request = HttpContext.Current.Request;
			var principal = HttpContext.Current.User as ClaimsPrincipal;
			return claimsAuthorizationManager.CheckAccess (new AuthorizationContext (principal, request.Url.AbsoluteUri, request.HttpMethod));
		}

		protected virtual void OnAuthorizeRequest (object sender, EventArgs args)
		{
			if (Authorize ())
				return;
			var application = (HttpApplication) sender;
			application.Response.StatusCode = 401;
			application.CompleteRequest ();
		}

		public override void Dispose ()
		{
			base.Dispose ();
			if (application != null) {
				application.AuthorizeRequest -= OnAuthorizeRequest;
				application = null;
			}
		}

		protected override void InitializeModule (HttpApplication context)
		{
			if (context == null)
				throw new ArgumentNullException ("context");
			application = context;
			context.AuthorizeRequest += OnAuthorizeRequest;
		}

		protected override void InitializePropertiesFromConfiguration ()
		{
			claimsAuthorizationManager = FederationConfiguration.IdentityConfiguration.ClaimsAuthorizationManager;
		}
	}
}
