//
// FederatedSessionExpiredException.cs: algorithms and keys of the machineKey section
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
using System.Runtime.Serialization;
using System.Security;
using System.Security.Permissions;

namespace System.IdentityModel.Services
{
	[Serializable]
	public class FederatedSessionExpiredException : FederatedAuthenticationSessionEndingException
	{
		DateTime expired;
		DateTime tested;

		public FederatedSessionExpiredException ()
		{
		}

		public FederatedSessionExpiredException (DateTime tested, DateTime expired) : this (tested, expired, null)
		{
		}

		public FederatedSessionExpiredException (DateTime tested, DateTime expired, Exception inner)
			: base (String.Format ("ID1004: The session expired at '{0}'. The current time is '{1}'.", expired, tested), inner)
		{
			this.tested = tested;
			this.expired = expired;
		}

		public FederatedSessionExpiredException (string message) : base (message)
		{
		}

		public FederatedSessionExpiredException (string message, Exception inner) : base (message, inner)
		{
		}

		protected FederatedSessionExpiredException (SerializationInfo info, StreamingContext context) : base (info, context)
		{
			expired = info.GetDateTime ("Expired");
			tested = info.GetDateTime ("Tested");
		}

		public DateTime Expired {
			get { return expired; }
		}

		public DateTime Tested {
			get { return tested; }
		}

		[SecurityCritical]
		[SecurityPermission (SecurityAction.LinkDemand, SerializationFormatter = true)]
		public override void GetObjectData (SerializationInfo info, StreamingContext context)
		{
			if (info == null)
				throw new ArgumentNullException ("info");

			base.GetObjectData (info, context);
			info.AddValue ("Expired", expired);
			info.AddValue ("Tested", tested);
		}
	}
}
