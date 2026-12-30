// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Security.Cryptography
{
	// The parts of ECCng that ECDsaCng and ECDiffieHellmanCng share.
	static partial class ECCng
	{
		internal static CngKey ImportEcdhParameters (ref ECParameters parameters)
		{
			return ImportParameters (ref parameters, ecdh: true);
		}

		internal static CngKey ImportEcdsaParameters (ref ECParameters parameters)
		{
			return ImportParameters (ref parameters, ecdh: false);
		}

		internal static byte[] EcdhParametersToBlob (ref ECParameters parameters, out CngKeyBlobFormat format, out string curveName)
		{
			return ParametersToBlob (ref parameters, true, out format, out curveName);
		}

		static CngKey ImportParameters (ref ECParameters parameters, bool ecdh)
		{
			CngKeyBlobFormat format;
			string curveName;
			byte[] blob = ParametersToBlob (ref parameters, ecdh, out format, out curveName);

			try {
				CngKey key = CngKey.Import (blob, curveName, format);
				key.ExportPolicy |= CngExportPolicies.AllowPlaintextExport;
				return key;
			} finally {
				Array.Clear (blob, 0, blob.Length);
			}
		}

		static byte[] ParametersToBlob (ref ECParameters parameters, bool ecdh, out CngKeyBlobFormat format, out string curveName)
		{
			parameters.Validate ();
			ECCurve curve = parameters.Curve;
			bool hasPrivateKey = parameters.D != null;

			if (curve.IsPrime) {
				curveName = null;
				format = hasPrivateKey ? CngKeyBlobFormat.EccFullPrivateBlob : CngKeyBlobFormat.EccFullPublicBlob;
				return GetPrimeCurveBlob (ref parameters, ecdh);
			}

			if (curve.IsNamed) {
				// ECCurve already tried to find the name of the OID.
				curveName = curve.Oid.FriendlyName;
				if (string.IsNullOrEmpty (curveName))
					throw new PlatformNotSupportedException (string.Format (SR.Cryptography_InvalidCurveOid, curve.Oid.Value));

				format = hasPrivateKey ? CngKeyBlobFormat.EccPrivateBlob : CngKeyBlobFormat.EccPublicBlob;
				return GetNamedCurveBlob (ref parameters, ecdh);
			}

			throw new PlatformNotSupportedException (string.Format (SR.Cryptography_CurveNotSupported, curve.CurveType));
		}

		internal static ECParameters ExportExplicitParameters (CngKey key, bool includePrivateParameters)
		{
			var parameters = new ECParameters ();
			byte[] blob = ExportFullKeyBlob (key, includePrivateParameters);

			try {
				ExportPrimeCurveParameters (ref parameters, blob, includePrivateParameters);
				return parameters;
			} finally {
				Array.Clear (blob, 0, blob.Length);
			}
		}

		internal static ECParameters ExportParameters (CngKey key, bool includePrivateParameters)
		{
			string curveName = key.GetCurveName ();
			if (string.IsNullOrEmpty (curveName))
				return ExportExplicitParameters (key, includePrivateParameters);

			var parameters = new ECParameters ();
			byte[] blob = ExportKeyBlob (key, includePrivateParameters);

			try {
				ExportNamedCurveParameters (ref parameters, blob, includePrivateParameters);
				parameters.Curve = ECCurve.CreateFromFriendlyName (curveName);
				return parameters;
			} finally {
				Array.Clear (blob, 0, blob.Length);
			}
		}
	}
}
