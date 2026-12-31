//
// ServiceCertificateElement.cs: algorithms and keys of the machineKey section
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
using System.Configuration;
using System.Security.Cryptography.X509Certificates;
using System.ServiceModel.Configuration;

namespace System.IdentityModel.Services
{
	public class ServiceCertificateElement : ConfigurationElement
	{
		public ServiceCertificateElement ()
		{
		}

		[ConfigurationProperty ("certificateReference", IsRequired = false)]
		public CertificateReferenceElement CertificateReference {
			get { return (CertificateReferenceElement) this ["certificateReference"]; }
			set { this ["certificateReference"] = value; }
		}

		internal X509Certificate2 GetCertificate ()
		{
			var reference = CertificateReference;
			if (!reference.ElementInformation.IsPresent)
				return null;

			var store = new X509Store (reference.StoreName, reference.StoreLocation);
			store.Open (OpenFlags.ReadOnly);
			try {
				var certificates = store.Certificates.Find (reference.X509FindType, reference.FindValue, false);
				if (certificates.Count != 1) {
					var error = new InvalidOperationException (String.Format (
						"ID1025: {0} certificates match the value '{1}' of '{2}' in the store '{3}' of '{4}'. Exactly one is needed.",
						certificates.Count, reference.FindValue, reference.X509FindType, reference.StoreName, reference.StoreLocation));
					throw new ConfigurationErrorsException ("ID1024: The certificateReference element is not valid. " + error.Message, error, reference.ElementInformation.Source, reference.ElementInformation.LineNumber);
				}
				return certificates [0];
			} finally {
				store.Close ();
			}
		}
	}
}
