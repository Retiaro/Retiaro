//
// Copyright (C) 2026 Retiaro contributors
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//
namespace System.Activities
{
	static class LocalAppContextSwitches
	{
		static readonly bool useMD5ForWFDebugger = Read ("Switch.System.Activities.UseMD5ForWFDebugger");

		internal static bool UseMD5ForWFDebugger { get { return useMD5ForWFDebugger; } }

		static bool Read (string name)
		{
			bool enabled;
			return AppContext.TryGetSwitch (name, out enabled) && enabled;
		}
	}
}
