//
// System.Net.SspiServerContext: the platforms without the Windows security packages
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

using System.Security.Authentication.ExtendedProtection;
using System.Security.Principal;

namespace System.Net
{
	sealed class SspiServerContext
	{
		public static bool IsSupported {
			get { return false; }
		}

		public static bool SupportsExtendedProtection {
			get { return false; }
		}

		public SspiServerContext (AuthenticationSchemes scheme, ExtendedProtectionPolicy policy, ChannelBinding binding)
		{
			throw new PlatformNotSupportedException ();
		}

		public AuthenticationSchemes Scheme {
			get { throw new PlatformNotSupportedException (); }
		}

		public bool IsCompleted {
			get { throw new PlatformNotSupportedException (); }
		}

		public string ProtocolName {
			get { throw new PlatformNotSupportedException (); }
		}

		public HttpStatusCode Accept (byte[] incoming, out byte[] outgoing)
		{
			throw new PlatformNotSupportedException ();
		}

		public HttpStatusCode CreatePrincipal (out WindowsPrincipal principal, out string serviceName)
		{
			throw new PlatformNotSupportedException ();
		}

		public bool CheckServiceName (ExtendedProtectionPolicy policy, bool secure, ServiceNameStore defaultServiceNames)
		{
			throw new PlatformNotSupportedException ();
		}

		public void Close ()
		{
		}
	}
}
