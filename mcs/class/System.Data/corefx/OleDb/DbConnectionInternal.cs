// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace System.Data.ProviderBase
{
	internal abstract partial class DbConnectionInternal
	{
		// Only used in the text of traces, which are always off
		internal int ObjectID => 0;
	}
}
