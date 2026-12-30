// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;

// The native tracing of .NET Framework needs a component that is not part of this runtime. Tracing is always off.
internal static class Bid
{
	internal static bool TraceOn => false;
	internal static bool ScopeOn => false;
	internal static bool AdvancedOn => false;

	internal static void Trace (string format, params object[] args)
	{
	}

	internal static void PutStr (string text)
	{
	}

	internal static void ScopeEnter (out IntPtr scope, string format, params object[] args)
	{
		scope = IntPtr.Zero;
	}

	internal static void ScopeLeave (ref IntPtr scope)
	{
	}
}
