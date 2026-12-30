// Generated from the .resx file of the same name; see its header for the origin of the texts.

using System.Globalization;
using System.Resources;

namespace System.Activities.DurableInstancing
{
	static class SR
	{
		static ResourceManager manager;

		internal static CultureInfo Culture { get; set; }

		internal static ResourceManager ResourceManager {
			get { return manager ?? (manager = new ResourceManager ("System.Activities.DurableInstancing.SR", typeof (SR).Assembly)); }
		}

		static string Get (string name)
		{
			return ResourceManager.GetString (name, Culture);
		}

		static string Get (string name, params object[] args)
		{
			return string.Format (Culture, ResourceManager.GetString (name, Culture), args);
		}

		internal static string CanNotDefineNullForAPromotion (object p0, object p1) { return Get ("CanNotDefineNullForAPromotion", p0, p1); }
		internal static string CannotPromoteAsSqlVariant (object p0, object p1) { return Get ("CannotPromoteAsSqlVariant", p0, p1); }
		internal static string CannotPromoteXNameTwiceInPromotion (object p0, object p1) { return Get ("CannotPromoteXNameTwiceInPromotion", p0, p1); }
		internal static string CleanupInProgress { get { return Get ("CleanupInProgress"); } }
		internal static string DatabaseUpgradeRequiredForCommand (object p0, object p1, object p2) { return Get ("DatabaseUpgradeRequiredForCommand", p0, p1, p2); }
		internal static string HostLockExpired { get { return Get ("HostLockExpired"); } }
		internal static string HostLockNotFound { get { return Get ("HostLockNotFound"); } }
		internal static string IdentityNotSupportedWithActivation { get { return Get ("IdentityNotSupportedWithActivation"); } }
		internal static string InstanceKeyMetadataChangesNotSupported { get { return Get ("InstanceKeyMetadataChangesNotSupported"); } }
		internal static string InstanceStoreReadOnly { get { return Get ("InstanceStoreReadOnly"); } }
		internal static string InvalidLockRenewalPeriod (object p0, object p1) { return Get ("InvalidLockRenewalPeriod", p0, p1); }
		internal static string InvalidMetadataValue (object p0, object p1) { return Get ("InvalidMetadataValue", p0, p1); }
		internal static string InvalidRunnableInstancesDetectionPeriod (object p0, object p1) { return Get ("InvalidRunnableInstancesDetectionPeriod", p0, p1); }
		internal static string MultipleLockOwnersNotSupported { get { return Get ("MultipleLockOwnersNotSupported"); } }
		internal static string NoPromotionsDefined (object p0) { return Get ("NoPromotionsDefined", new object[] { p0 }); }
		internal static string NonWASActivationNotSupported { get { return Get ("NonWASActivationNotSupported"); } }
		internal static string PromotionAlreadyDefined (object p0) { return Get ("PromotionAlreadyDefined", new object[] { p0 }); }
		internal static string PromotionTooManyDefined (object p0, object p1, object p2, object p3) { return Get ("PromotionTooManyDefined", p0, p1, p2, p3); }
		internal static string TimeoutOnSqlOperation (object p0) { return Get ("TimeoutOnSqlOperation", new object[] { p0 }); }
		internal static string TryLoadRequiresWorkflowType { get { return Get ("TryLoadRequiresWorkflowType"); } }
		internal static string UnknownCompressionOption (object p0) { return Get ("UnknownCompressionOption", new object[] { p0 }); }
		internal static string UnknownDatabaseVersion { get { return Get ("UnknownDatabaseVersion"); } }
		internal static string UnknownSprocResult (object p0) { return Get ("UnknownSprocResult", new object[] { p0 }); }
	}
}
