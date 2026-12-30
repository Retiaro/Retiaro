//
// DiagnosticUtility for the reference source of System.ServiceModel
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

using System.Diagnostics;
using System.Runtime;
using System.Runtime.Diagnostics;
using System.ServiceModel.Diagnostics;
using EventLogger = System.Runtime.Diagnostics.EventLogger;

namespace System.ServiceModel
{
	static partial class DiagnosticUtility
	{
		const string TraceSourceName = "System.ServiceModel";
		internal const string EventSourceName = TraceSourceName + " 4.0.0.0";

		static readonly LegacyDiagnosticTrace trace = new LegacyDiagnosticTrace (TraceSourceKind.DiagnosticTraceSource, TraceSourceName, EventSourceName);
		static readonly ExceptionUtility exception_utility = new ExceptionUtility (TraceSourceName, EventSourceName, trace, FxTrace.Exception);
		static readonly Utility utility = new Utility (exception_utility);
		static bool tracing_enabled = trace.TracingEnabled;
		static bool should_use_activity = trace.ShouldUseActivity;

		internal static LegacyDiagnosticTrace DiagnosticTrace {
			get { return trace; }
		}

		internal static ExceptionUtility ExceptionUtility {
			get { return exception_utility; }
		}

		internal static Utility Utility {
			get { return utility; }
		}

		internal static EventLogger EventLog {
			get { return new EventLogger (EventSourceName, trace); }
		}

		internal static EventLogger UnsafeEventLog {
			get { return EventLogger.UnsafeCreateEventLogger (EventSourceName, trace); }
		}

		internal static bool TracingEnabled {
			get { return tracing_enabled; }
			set { tracing_enabled = value; }
		}

		internal static bool ShouldUseActivity {
			get { return should_use_activity; }
			set { should_use_activity = value; }
		}

		internal static SourceLevels Level {
			get { return trace.Level; }
			set { trace.Level = value; }
		}

		internal static bool ShouldTrace (TraceEventType type)
		{
			return trace.ShouldTrace (type);
		}

		internal static bool ShouldTraceCritical {
			get { return ShouldTrace (TraceEventType.Critical); }
		}

		internal static bool ShouldTraceError {
			get { return ShouldTrace (TraceEventType.Error); }
		}

		internal static bool ShouldTraceWarning {
			get { return ShouldTrace (TraceEventType.Warning); }
		}

		internal static bool ShouldTraceInformation {
			get { return ShouldTrace (TraceEventType.Information); }
		}

		internal static bool ShouldTraceVerbose {
			get { return ShouldTrace (TraceEventType.Verbose); }
		}

		internal static void TraceHandledException (Exception exception, TraceEventType type)
		{
			exception_utility.DiagnosticTraceHandledException (exception, type);
		}

		[Conditional ("DEBUG")]
		internal static void DebugAssert (string message)
		{
			Debug.Fail (message);
		}

		[Conditional ("DEBUG")]
		internal static void DebugAssert (bool condition, string message)
		{
			Debug.Assert (condition, message);
		}

		// The exception of a callback that has no caller: nobody can handle it.
		internal static void InvokeFinalHandler (Exception exception)
		{
			Fx.AssertAndFailFast (exception.ToString ());
		}

		internal static Exception FailFast (string message)
		{
			exception_utility.TraceFailFast (message);
			Environment.FailFast (message);
			return null;
		}
	}
}
