//
// Security audit of the services, in the Application event log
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
using System.ServiceModel.Channels;

namespace System.ServiceModel.Security
{
	static class SecurityAuditHelper
	{
		const string Source = "ServiceModel Audit 4.0.0.0";

		// Only the Application log: AuditLogLocation.Security is refused.
		public static bool IsSecurityAuditSupported {
			get { return false; }
		}

		static void Write (AuditLogLocation location, bool suppressFailure, bool success, string name, string details, Exception exception)
		{
			try {
				if (location == AuditLogLocation.Security)
					throw new PlatformNotSupportedException (SR.GetString (SR.SecurityAuditPlatformNotSupported));

				string text = name + (success ? " succeeded." : " failed.") + Environment.NewLine + details;
				if (exception != null)
					text += Environment.NewLine + "Error: " + exception.GetType ().Name + ": " + exception.Message;
				EventLog.WriteEntry (Source, text, success ? EventLogEntryType.Information : EventLogEntryType.Error);
			} catch (Exception e) {
				// The caller refuses the call when the audit is required and fails.
				if (!suppressFailure || Fx.IsFatal (e))
					throw;
			}
		}

		static string Describe (Message message, Uri service, string action, string identity)
		{
			string text = "Service: " + service + Environment.NewLine;
			if (action != null)
				text += "Action: " + action + Environment.NewLine;
			text += "ClientIdentity: " + identity;
			if (message != null && message.Headers.RelatesTo == null && message.Headers.MessageId != null)
				text += Environment.NewLine + "MessageId: " + message.Headers.MessageId;
			return text;
		}

		public static void WriteMessageAuthenticationSuccessEvent (AuditLogLocation location, bool suppressFailure, Message message, Uri service, string action, string identity)
		{
			Write (location, suppressFailure, true, "Message authentication", Describe (message, service, action, identity), null);
		}

		public static void WriteMessageAuthenticationFailureEvent (AuditLogLocation location, bool suppressFailure, Message message, Uri service, string action, string identity, Exception exception)
		{
			Write (location, suppressFailure, false, "Message authentication", Describe (message, service, action, identity), exception);
		}

		public static void WriteTransportAuthenticationSuccessEvent (AuditLogLocation location, bool suppressFailure, Message message, Uri service, string identity)
		{
			Write (location, suppressFailure, true, "Transport authentication", Describe (message, service, null, identity), null);
		}

		public static void WriteTransportAuthenticationFailureEvent (AuditLogLocation location, bool suppressFailure, Message message, Uri service, string identity, Exception exception)
		{
			Write (location, suppressFailure, false, "Transport authentication", Describe (message, service, null, identity), exception);
		}

		public static void WriteSecurityNegotiationSuccessEvent (AuditLogLocation location, bool suppressFailure, Message message, Uri service, string action, string identity, string negotiation)
		{
			Write (location, suppressFailure, true, "Security negotiation", Describe (message, service, action, identity) + Environment.NewLine + "Negotiation: " + negotiation, null);
		}

		public static void WriteSecurityNegotiationFailureEvent (AuditLogLocation location, bool suppressFailure, Message message, Uri service, string action, string identity, string negotiation, Exception exception)
		{
			Write (location, suppressFailure, false, "Security negotiation", Describe (message, service, action, identity) + Environment.NewLine + "Negotiation: " + negotiation, exception);
		}

		static string DescribeAuthorization (Message message, Uri service, string action, string identity, string context, string manager)
		{
			return Describe (message, service, action, identity) + Environment.NewLine + "AuthorizationContext: " + context + Environment.NewLine + "ServiceAuthorizationManager: " + manager;
		}

		public static void WriteServiceAuthorizationSuccessEvent (AuditLogLocation location, bool suppressFailure, Message message, Uri service, string action, string identity, string context, string manager)
		{
			Write (location, suppressFailure, true, "Service authorization", DescribeAuthorization (message, service, action, identity, context, manager), null);
		}

		public static void WriteServiceAuthorizationFailureEvent (AuditLogLocation location, bool suppressFailure, Message message, Uri service, string action, string identity, string context, string manager, Exception exception)
		{
			Write (location, suppressFailure, false, "Service authorization", DescribeAuthorization (message, service, action, identity, context, manager), exception);
		}

		public static void WriteImpersonationSuccessEvent (AuditLogLocation location, bool suppressFailure, string operation, string identity)
		{
			Write (location, suppressFailure, true, "Impersonation", "Operation: " + operation + Environment.NewLine + "ClientIdentity: " + identity, null);
		}

		public static void WriteImpersonationFailureEvent (AuditLogLocation location, bool suppressFailure, string operation, string identity, Exception exception)
		{
			Write (location, suppressFailure, false, "Impersonation", "Operation: " + operation + Environment.NewLine + "ClientIdentity: " + identity, exception);
		}
	}
}
