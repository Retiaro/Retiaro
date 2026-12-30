//
// FxTrace for the reference source of System.IdentityModel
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

using System.Runtime;
using System.Runtime.Diagnostics;

namespace System.IdentityModel
{
	static partial class FxTrace
	{
		const string EventSourceName = "System.IdentityModel 4.0.0.0";

		static EtwDiagnosticTrace trace;
		static ExceptionTrace exception;

		internal static EtwDiagnosticTrace Trace {
			get { return trace ?? (trace = new EtwDiagnosticTrace (EventSourceName, Guid.Empty)); }
		}

		internal static ExceptionTrace Exception {
			get { return exception ?? (exception = new ExceptionTrace (EventSourceName, Trace)); }
		}

		// The events for Event Tracing for Windows are never enabled.
		internal const bool ShouldTraceCritical = false;
		internal const bool ShouldTraceError = false;
		internal const bool ShouldTraceWarning = false;
		internal const bool ShouldTraceInformation = false;
		internal const bool ShouldTraceVerbose = false;
		internal const bool ShouldTraceCriticalToTraceSource = false;
		internal const bool ShouldTraceErrorToTraceSource = false;
		internal const bool ShouldTraceWarningToTraceSource = false;
		internal const bool ShouldTraceInformationToTraceSource = false;
		internal const bool ShouldTraceVerboseToTraceSource = false;

		internal static bool IsEventEnabled (int index)
		{
			return false;
		}

		internal static void UpdateEventDefinitions (EventDescriptor [] descriptors, ushort [] events)
		{
		}
	}
}
