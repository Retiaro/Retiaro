//
// Copyright (C) 2026 Retiaro contributors
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//
using System.Diagnostics;
using System.Runtime;
using System.Runtime.Diagnostics;

namespace System.Activities.DurableInstancing
{
	// Exceptions and traces of this assembly go to the System.Activities.DurableInstancing trace source
	// and to the same event provider as the rest of the framework.
	static class FxTrace
	{
		const string EventSourceName = "System.Activities.DurableInstancing";

		static readonly object syncRoot = new object ();
		static EtwDiagnosticTrace trace;
		static ExceptionTrace exception;
		static EventDescriptor[] eventDescriptors;
		static volatile bool[] enabledEvents;

		internal static EtwDiagnosticTrace Trace {
			get {
				if (trace == null) {
					lock (syncRoot) {
						if (trace == null) {
							var created = new EtwDiagnosticTrace (EventSourceName, EtwDiagnosticTrace.DefaultEtwProviderId);
							created.RefreshState += UpdateEnabledEvents;
							trace = created;
						}
					}
				}
				return trace;
			}
		}

		internal static ExceptionTrace Exception {
			get { return exception ?? (exception = new ExceptionTrace (EventSourceName, Trace)); }
		}

		internal static bool ShouldTraceError { get { return Trace.ShouldTrace (TraceEventLevel.Error); } }
		internal static bool ShouldTraceWarning { get { return Trace.ShouldTrace (TraceEventLevel.Warning); } }
		internal static bool ShouldTraceInformation { get { return Trace.ShouldTrace (TraceEventLevel.Informational); } }
		internal static bool ShouldTraceVerbose { get { return Trace.ShouldTrace (TraceEventLevel.Verbose); } }

		internal static bool ShouldTraceErrorToTraceSource { get { return Trace.ShouldTraceToTraceSource (TraceEventLevel.Error); } }
		internal static bool ShouldTraceWarningToTraceSource { get { return Trace.ShouldTraceToTraceSource (TraceEventLevel.Warning); } }
		internal static bool ShouldTraceInformationToTraceSource { get { return Trace.ShouldTraceToTraceSource (TraceEventLevel.Informational); } }
		internal static bool ShouldTraceVerboseToTraceSource { get { return Trace.ShouldTraceToTraceSource (TraceEventLevel.Verbose); } }

		internal static bool IsEventEnabled (int index)
		{
			bool[] enabled = enabledEvents;
			return enabled != null && index >= 0 && index < enabled.Length && enabled [index];
		}

		internal static void UpdateEventDefinitions (EventDescriptor[] descriptors, ushort[] end2EndEvents)
		{
			lock (syncRoot)
				eventDescriptors = descriptors;
			UpdateEnabledEvents ();
		}

		static void UpdateEnabledEvents ()
		{
			lock (syncRoot) {
				if (eventDescriptors == null || trace == null)
					return;
				var enabled = new bool [eventDescriptors.Length];
				for (int i = 0; i < enabled.Length; i++)
					enabled [i] = trace.IsEtwEventEnabled (ref eventDescriptors [i], false);
				enabledEvents = enabled;
			}
		}
	}
}
