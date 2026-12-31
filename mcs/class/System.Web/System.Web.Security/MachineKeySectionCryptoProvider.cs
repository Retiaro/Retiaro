//
// MachineKeySectionCryptoProvider.cs: algorithms and keys of the machineKey section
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
using System.Security.Cryptography;
using System.Web.Configuration;

namespace System.Web.Security.Cryptography
{
	sealed class MachineKeySectionCryptoProvider : ICryptoAlgorithmFactory, IMasterKeyProvider
	{
		sealed class DataProtectorService : ICryptoService
		{
			readonly MachineKeySection section;
			readonly Purpose purpose;

			public DataProtectorService (MachineKeySection section, Purpose purpose)
			{
				this.section = section;
				this.purpose = purpose;
			}

			DataProtector Create ()
			{
				DataProtector protector = null;
				Exception inner = null;
				try {
					protector = DataProtector.Create (section.DataProtectorType, section.ApplicationName, purpose.PrimaryPurpose, purpose.SpecificPurposes);
				} catch (Exception e) {
					inner = e;
				}
				if (protector == null)
					throw new ConfigurationErrorsException (SR.GetString (SR.MachineKeyDataProtectorFactory_FactoryCreationFailed), inner);
				return protector;
			}

			public byte[] Protect (byte[] clearData)
			{
				DataProtector protector = Create ();
				using (protector as IDisposable)
					return protector.Protect (clearData);
			}

			public byte[] Unprotect (byte[] protectedData)
			{
				DataProtector protector = Create ();
				using (protector as IDisposable)
					return protector.Unprotect (protectedData);
			}
		}

		readonly MachineKeySection section;

		public MachineKeySectionCryptoProvider (MachineKeySection section)
		{
			this.section = section;
		}

		public ICryptoService GetCryptoService (Purpose purpose)
		{
			ICryptoService service;
			if (!String.IsNullOrWhiteSpace (section.DataProtectorType)) {
				service = new DataProtectorService (section, purpose);
			} else {
				GetEncryptionAlgorithm ().Dispose ();
				GetValidationAlgorithm ().Dispose ();
				service = new NetFXCryptoService (this, SP800_108.DeriveKey (GetEncryptionKey (), purpose), SP800_108.DeriveKey (GetValidationKey (), purpose));
			}
			return new HomogenizingCryptoServiceWrapper (service);
		}

		public SymmetricAlgorithm GetEncryptionAlgorithm ()
		{
			SymmetricAlgorithm algorithm = null;
			try {
				algorithm = section.GetDecryptionAlgorithm ();
			} catch (ConfigurationErrorsException) {
			}
			if (algorithm == null)
				throw new ConfigurationErrorsException (SR.GetString (SR.Wrong_decryption_enum));
			return algorithm;
		}

		public KeyedHashAlgorithm GetValidationAlgorithm ()
		{
			KeyedHashAlgorithm algorithm = null;
			switch (section.Validation) {
			case MachineKeyValidation.MD5:
			case MachineKeyValidation.TripleDES:
			case MachineKeyValidation.AES:
				break;
			default:
				algorithm = section.GetValidationAlgorithm ();
				break;
			}
			if (algorithm == null)
				throw new ConfigurationErrorsException (SR.GetString (SR.Wrong_validation_enum_FX45));
			return algorithm;
		}

		public CryptographicKey GetEncryptionKey ()
		{
			try {
				return new CryptographicKey (section.GetDecryptionKey ());
			} catch (ArgumentException) {
				throw new ConfigurationErrorsException (SR.GetString (SR.Invalid_decryption_key));
			}
		}

		public CryptographicKey GetValidationKey ()
		{
			try {
				return new CryptographicKey (section.GetValidationKey ());
			} catch (ArgumentException) {
				throw new ConfigurationErrorsException (SR.GetString (SR.Invalid_validation_key));
			}
		}
	}
}
