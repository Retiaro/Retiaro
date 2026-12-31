//
// MembershipUserNameSecurityTokenHandler.cs: algorithms and keys of the machineKey section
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
using System.Collections.ObjectModel;
using System.IdentityModel.Tokens;
using System.Security;
using System.Security.Claims;
using System.Web.Security;
using System.Xml;

namespace System.IdentityModel.Services.Tokens
{
	public class MembershipUserNameSecurityTokenHandler : UserNameSecurityTokenHandler
	{
		const string RequirementElement = "userNameSecurityTokenHandlerRequirement";
		const string ProviderNameAttribute = "membershipProviderName";

		MembershipProvider provider;

		public MembershipUserNameSecurityTokenHandler () : this (Membership.Provider)
		{
		}

		public MembershipUserNameSecurityTokenHandler (MembershipProvider provider)
		{
			if (provider == null)
				throw new ArgumentNullException ("provider");
			this.provider = provider;
		}

		public override bool CanValidateToken {
			get { return true; }
		}

		public MembershipProvider MembershipProvider {
			get { return provider; }
			set {
				if (value == null)
					throw new ArgumentNullException ("value");
				provider = value;
			}
		}

		public override void LoadCustomConfiguration (XmlNodeList customConfigElements)
		{
			if (customConfigElements == null)
				throw new ArgumentNullException ("customConfigElements");

			var elements = new List<XmlElement> ();
			foreach (XmlNode node in customConfigElements)
				if (node is XmlElement)
					elements.Add ((XmlElement) node);
			if (elements.Count != 1)
				throw new InvalidOperationException (String.Format ("ID7005: The handler needs one '{0}' element.", RequirementElement));
			if (elements [0].LocalName != RequirementElement)
				throw new InvalidOperationException (String.Format ("ID7006: The element '{0}' is not valid. The expected element is '{1}'.", elements [0].LocalName, RequirementElement));

			string name = null;
			foreach (XmlAttribute attribute in elements [0].Attributes) {
				if (attribute.LocalName != ProviderNameAttribute)
					throw new InvalidOperationException (String.Format ("ID7004: The attribute '{0}' of the element '{1}' is not valid.", attribute.LocalName, RequirementElement));
				name = attribute.Value;
			}
			var configured = String.IsNullOrEmpty (name) ? Membership.Provider : Membership.Providers [name];
			if (configured == null)
				throw new InvalidOperationException (String.Format ("ID4064: There is no membership provider with the name '{0}'.", name));
			provider = configured;
		}

		[SecuritySafeCritical]
		public override ReadOnlyCollection<ClaimsIdentity> ValidateToken (SecurityToken token)
		{
			if (token == null)
				throw new ArgumentNullException ("token");
			var userName = token as UserNameSecurityToken;
			if (userName == null)
				throw new ArgumentException (String.Format ("The token must be of the type '{0}'.", typeof (UserNameSecurityToken)), "token");
			if (Configuration == null)
				throw new InvalidOperationException ("The handler has no configuration.");

			try {
				if (!provider.ValidateUser (userName.UserName, userName.Password))
					throw new SecurityTokenValidationException (String.Format ("The user name or the password of '{0}' is not valid.", userName.UserName));

				var identity = new ClaimsIdentity (new [] {
					new Claim (ClaimTypes.Name, userName.UserName),
					new Claim (ClaimTypes.AuthenticationInstant, XmlConvert.ToString (DateTime.UtcNow, "yyyy-MM-ddTHH:mm:ss.fffZ"), ClaimValueTypes.DateTime),
					new Claim (ClaimTypes.AuthenticationMethod, AuthenticationMethods.Password)
				}, "Password");

				if (Configuration.SaveBootstrapContext)
					identity.BootstrapContext = new BootstrapContext (RetainPassword ? userName : new UserNameSecurityToken (userName.UserName, null), this);

				TraceTokenValidationSuccess (token);
				return new List<ClaimsIdentity> { identity }.AsReadOnly ();
			} catch (Exception e) {
				TraceTokenValidationFailure (token, e.Message);
				throw;
			}
		}
	}
}
