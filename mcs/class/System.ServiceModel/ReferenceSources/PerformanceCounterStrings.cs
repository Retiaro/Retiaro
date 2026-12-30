//
// Names of the performance counters of System.ServiceModel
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

namespace System.ServiceModel.Diagnostics
{
	// The counters are never created: PerformanceCountersFactory turns them off.
	static class PerformanceCounterStrings
	{
		internal static class SERVICEMODELENDPOINT
		{
			internal const string ECallDuration = "ECallDuration";
			internal const string ECallDurationBase = "ECallDurationBase";
			internal const string ECalls = "ECalls";
			internal const string ECallsFailed = "ECallsFailed";
			internal const string ECallsFailedPerSecond = "ECallsFailedPerSecond";
			internal const string ECallsFaulted = "ECallsFaulted";
			internal const string ECallsFaultedPerSecond = "ECallsFaultedPerSecond";
			internal const string ECallsOutstanding = "ECallsOutstanding";
			internal const string ECallsPerSecond = "ECallsPerSecond";
			internal const string ERMMessagesDropped = "ERMMessagesDropped";
			internal const string ERMMessagesDroppedPerSecond = "ERMMessagesDroppedPerSecond";
			internal const string ERMSessionsFaulted = "ERMSessionsFaulted";
			internal const string ERMSessionsFaultedPerSecond = "ERMSessionsFaultedPerSecond";
			internal const string ESecurityCallsNotAuthorized = "ESecurityCallsNotAuthorized";
			internal const string ESecurityCallsNotAuthorizedPerSecond = "ESecurityCallsNotAuthorizedPerSecond";
			internal const string ESecurityValidationAuthenticationFailures = "ESecurityValidationAuthenticationFailures";
			internal const string ESecurityValidationAuthenticationFailuresPerSecond = "ESecurityValidationAuthenticationFailuresPerSecond";
			internal const string ETxFlowed = "ETxFlowed";
			internal const string ETxFlowedPerSecond = "ETxFlowedPerSecond";
			internal const string EndpointPerfCounters = "EndpointPerfCounters";
		}

		internal static class SERVICEMODELOPERATION
		{
			internal const string CallDuration = "CallDuration";
			internal const string CallDurationBase = "CallDurationBase";
			internal const string Calls = "Calls";
			internal const string CallsFailed = "CallsFailed";
			internal const string CallsFailedPerSecond = "CallsFailedPerSecond";
			internal const string CallsFaulted = "CallsFaulted";
			internal const string CallsFaultedPerSecond = "CallsFaultedPerSecond";
			internal const string CallsOutstanding = "CallsOutstanding";
			internal const string CallsPerSecond = "CallsPerSecond";
			internal const string OperationPerfCounters = "OperationPerfCounters";
			internal const string SecurityCallsNotAuthorized = "SecurityCallsNotAuthorized";
			internal const string SecurityCallsNotAuthorizedPerSecond = "SecurityCallsNotAuthorizedPerSecond";
			internal const string SecurityValidationAuthenticationFailures = "SecurityValidationAuthenticationFailures";
			internal const string SecurityValidationAuthenticationFailuresPerSecond = "SecurityValidationAuthenticationFailuresPerSecond";
			internal const string TxFlowed = "TxFlowed";
			internal const string TxFlowedPerSecond = "TxFlowedPerSecond";
		}

		internal static class SERVICEMODELSERVICE
		{
			internal const string CallsPercentMaxConcurrentCalls = "CallsPercentMaxConcurrentCalls";
			internal const string CallsPercentMaxConcurrentCallsBase = "CallsPercentMaxConcurrentCallsBase";
			internal const string InstancesPercentMaxConcurrentInstances = "InstancesPercentMaxConcurrentInstances";
			internal const string InstancesPercentMaxConcurrentInstancesBase = "InstancesPercentMaxConcurrentInstancesBase";
			internal const string MsmqDroppedMessages = "MsmqDroppedMessages";
			internal const string MsmqDroppedMessagesPerSecond = "MsmqDroppedMessagesPerSecond";
			internal const string MsmqPoisonMessages = "MsmqPoisonMessages";
			internal const string MsmqPoisonMessagesPerSecond = "MsmqPoisonMessagesPerSecond";
			internal const string MsmqRejectedMessages = "MsmqRejectedMessages";
			internal const string MsmqRejectedMessagesPerSecond = "MsmqRejectedMessagesPerSecond";
			internal const string SCallDuration = "SCallDuration";
			internal const string SCallDurationBase = "SCallDurationBase";
			internal const string SCalls = "SCalls";
			internal const string SCallsFailed = "SCallsFailed";
			internal const string SCallsFailedPerSecond = "SCallsFailedPerSecond";
			internal const string SCallsFaulted = "SCallsFaulted";
			internal const string SCallsFaultedPerSecond = "SCallsFaultedPerSecond";
			internal const string SCallsOutstanding = "SCallsOutstanding";
			internal const string SCallsPerSecond = "SCallsPerSecond";
			internal const string SInstances = "SInstances";
			internal const string SInstancesPerSecond = "SInstancesPerSecond";
			internal const string SRMMessagesDropped = "SRMMessagesDropped";
			internal const string SRMMessagesDroppedPerSecond = "SRMMessagesDroppedPerSecond";
			internal const string SRMSessionsFaulted = "SRMSessionsFaulted";
			internal const string SRMSessionsFaultedPerSecond = "SRMSessionsFaultedPerSecond";
			internal const string SSecurityCallsNotAuthorized = "SSecurityCallsNotAuthorized";
			internal const string SSecurityCallsNotAuthorizedPerSecond = "SSecurityCallsNotAuthorizedPerSecond";
			internal const string SSecurityValidationAuthenticationFailures = "SSecurityValidationAuthenticationFailures";
			internal const string SSecurityValidationAuthenticationFailuresPerSecond = "SSecurityValidationAuthenticationFailuresPerSecond";
			internal const string STxAborted = "STxAborted";
			internal const string STxAbortedPerSecond = "STxAbortedPerSecond";
			internal const string STxCommitted = "STxCommitted";
			internal const string STxCommittedPerSecond = "STxCommittedPerSecond";
			internal const string STxFlowed = "STxFlowed";
			internal const string STxFlowedPerSecond = "STxFlowedPerSecond";
			internal const string STxInDoubt = "STxInDoubt";
			internal const string STxInDoubtPerSecond = "STxInDoubtPerSecond";
			internal const string ServicePerfCounters = "ServicePerfCounters";
			internal const string SessionsPercentMaxConcurrentSessions = "SessionsPercentMaxConcurrentSessions";
			internal const string SessionsPercentMaxConcurrentSessionsBase = "SessionsPercentMaxConcurrentSessionsBase";
		}
	}
}
