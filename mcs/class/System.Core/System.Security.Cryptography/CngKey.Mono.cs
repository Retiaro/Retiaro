// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Microsoft.Win32.SafeHandles;

namespace System.Security.Cryptography
{
	public sealed partial class CngKey
	{
		// The name that the elliptic curve half of this class, from corefx, uses.
		SafeNCryptKeyHandle _keyHandle {
			get { return m_keyHandle; }
		}
	}
}
