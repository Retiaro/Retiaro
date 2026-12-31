//
// ClaimsPrincipalPermission.cs: algorithms and keys of the machineKey section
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
using System.IdentityModel.Configuration;
using System.Security;
using System.Security.Claims;
using System.Security.Permissions;
using System.Threading;

namespace System.IdentityModel.Services
{
	[Serializable]
	public sealed class ClaimsPrincipalPermission : IPermission, IUnrestrictedPermission
	{
		[Serializable]
		struct ResourceAction : IEquatable<ResourceAction>
		{
			public readonly string Resource;
			public readonly string Action;

			public ResourceAction (string resource, string action)
			{
				if (String.IsNullOrEmpty (resource))
					throw new ArgumentException ("resource");
				if (action == null)
					throw new ArgumentNullException ("action");
				if (action.Length == 0)
					throw new ArgumentException ("action");
				Resource = resource;
				Action = action;
			}

			public bool Equals (ResourceAction other)
			{
				return Resource == other.Resource && Action == other.Action;
			}

			public override bool Equals (object obj)
			{
				return obj is ResourceAction && Equals ((ResourceAction) obj);
			}

			public override int GetHashCode ()
			{
				return Resource.GetHashCode () ^ Action.GetHashCode ();
			}
		}

		List<ResourceAction> pairs = new List<ResourceAction> ();

		public ClaimsPrincipalPermission (string resource, string action)
		{
			pairs.Add (new ResourceAction (resource, action));
		}

		ClaimsPrincipalPermission (IEnumerable<ResourceAction> pairs)
		{
			foreach (var pair in pairs)
				if (!this.pairs.Contains (pair))
					this.pairs.Add (pair);
		}

		public static void CheckAccess (string resource, string action)
		{
			new ClaimsPrincipalPermission (resource, action).Demand ();
		}

		public IPermission Copy ()
		{
			return new ClaimsPrincipalPermission (pairs);
		}

		public void Demand ()
		{
			if (SystemIdentityModelSection.Current == null)
				throw new InvalidOperationException ("ID7024: The permission cannot be checked without a system.identityModel configuration section.",
					new InvalidOperationException ("ID7027: There is no system.identityModel configuration section."));
			var manager = FederatedAuthentication.FederationConfiguration.IdentityConfiguration.ClaimsAuthorizationManager;
			if (manager == null)
				throw new InvalidOperationException ("There is no ClaimsAuthorizationManager.");
			var principal = Thread.CurrentPrincipal as ClaimsPrincipal;
			if (principal == null)
				throw new InvalidOperationException ("ID4286: The current principal is not a ClaimsPrincipal.");
			foreach (var pair in pairs)
				if (!manager.CheckAccess (new AuthorizationContext (principal, pair.Resource, pair.Action)))
					throw new SecurityException (String.Format ("ID4266: The current principal is not authorized to perform the action '{0}' on the resource '{1}'.", pair.Action, pair.Resource));
		}

		public IPermission Intersect (IPermission target)
		{
			var other = target as ClaimsPrincipalPermission;
			if (other == null)
				return null;
			return new ClaimsPrincipalPermission (pairs.FindAll (other.pairs.Contains));
		}

		public bool IsSubsetOf (IPermission target)
		{
			var other = target as ClaimsPrincipalPermission;
			return other != null && pairs.TrueForAll (other.pairs.Contains);
		}

		public IPermission Union (IPermission target)
		{
			var other = target as ClaimsPrincipalPermission;
			if (other == null)
				return null;
			var all = new List<ResourceAction> (other.pairs);
			all.AddRange (pairs);
			return new ClaimsPrincipalPermission (all);
		}

		public void FromXml (SecurityElement element)
		{
			if (element == null)
				throw new ArgumentNullException ("element");
			if (element.Tag != "IPermission")
				throw new InvalidOperationException (String.Format ("ID4285: The element '{0}' is not valid. The expected element is 'IPermission'.", element.Tag));
			if (element.Children == null)
				throw new ArgumentException ("The element has no resource and action.", "element");
			var read = new List<ResourceAction> (pairs);
			foreach (SecurityElement child in element.Children)
				read.Add (new ResourceAction (child.Attribute ("resource"), child.Attribute ("action")));
			pairs = read;
		}

		public SecurityElement ToXml ()
		{
			var element = new SecurityElement ("IPermission");
			element.AddAttribute ("class", SecurityElement.Escape (GetType ().AssemblyQualifiedName));
			element.AddAttribute ("version", "1");
			foreach (var pair in pairs) {
				var child = new SecurityElement ("ResourceAction");
				child.AddAttribute ("resource", pair.Resource);
				child.AddAttribute ("action", pair.Action);
				element.AddChild (child);
			}
			return element;
		}

		public bool IsUnrestricted ()
		{
			return true;
		}
	}
}
