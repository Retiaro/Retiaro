// Generated from the .resx file of the same name; see its header for the origin of the texts.

using System.Globalization;
using System.Resources;

static class SRCore
{
	static ResourceManager manager;

	internal static CultureInfo Culture { get; set; }

	internal static ResourceManager ResourceManager {
		get { return manager ?? (manager = new ResourceManager ("System.Runtime.DurableInstancing.SRCore", typeof (SRCore).Assembly)); }
	}

	static string Get (string name)
	{
		return ResourceManager.GetString (name, Culture);
	}

	static string Get (string name, params object[] args)
	{
		return string.Format (Culture, ResourceManager.GetString (name, Culture), args);
	}

	internal static string AlreadyBoundToInstance { get { return Get ("AlreadyBoundToInstance"); } }
	internal static string AlreadyBoundToOwner { get { return Get ("AlreadyBoundToOwner"); } }
	internal static string AsyncTransactionException { get { return Get ("AsyncTransactionException"); } }
	internal static string BindLockRequiresCommandFlag { get { return Get ("BindLockRequiresCommandFlag"); } }
	internal static string BindReclaimSucceeded { get { return Get ("BindReclaimSucceeded"); } }
	internal static string BindReclaimedLockException { get { return Get ("BindReclaimedLockException"); } }
	internal static string CannotAcquireLockDefault { get { return Get ("CannotAcquireLockDefault"); } }
	internal static string CannotAcquireLockSpecific (object p0) { return Get ("CannotAcquireLockSpecific", new object[] { p0 }); }
	internal static string CannotAcquireLockSpecificWithOwner (object p0, object p1) { return Get ("CannotAcquireLockSpecificWithOwner", p0, p1); }
	internal static string CannotCompleteWithKeys { get { return Get ("CannotCompleteWithKeys"); } }
	internal static string CannotCreateContextWithNullId { get { return Get ("CannotCreateContextWithNullId"); } }
	internal static string CannotInvokeBindingFromNonBinding { get { return Get ("CannotInvokeBindingFromNonBinding"); } }
	internal static string CannotInvokeTransactionalFromNonTransactional { get { return Get ("CannotInvokeTransactionalFromNonTransactional"); } }
	internal static string CannotReplaceTransaction { get { return Get ("CannotReplaceTransaction"); } }
	internal static string CommandExecutionCannotOverlap { get { return Get ("CommandExecutionCannotOverlap"); } }
	internal static string CompletedMustNotHaveAssociatedKeys { get { return Get ("CompletedMustNotHaveAssociatedKeys"); } }
	internal static string ContextAlreadyBoundToInstance { get { return Get ("ContextAlreadyBoundToInstance"); } }
	internal static string ContextAlreadyBoundToLock { get { return Get ("ContextAlreadyBoundToLock"); } }
	internal static string ContextAlreadyBoundToOwner { get { return Get ("ContextAlreadyBoundToOwner"); } }
	internal static string ContextMustBeBoundToInstance { get { return Get ("ContextMustBeBoundToInstance"); } }
	internal static string ContextMustBeBoundToOwner { get { return Get ("ContextMustBeBoundToOwner"); } }
	internal static string ContextNotFromThisStore { get { return Get ("ContextNotFromThisStore"); } }
	internal static string CouldNotResolveNamespacePrefix (object p0) { return Get ("CouldNotResolveNamespacePrefix", new object[] { p0 }); }
	internal static string DoNotCompleteTryCommandWithPendingReclaim { get { return Get ("DoNotCompleteTryCommandWithPendingReclaim"); } }
	internal static string ExecuteMustBeNested { get { return Get ("ExecuteMustBeNested"); } }
	internal static string GenericInstanceCommand (object p0) { return Get ("GenericInstanceCommand", new object[] { p0 }); }
	internal static string GenericInstanceCommandNull { get { return Get ("GenericInstanceCommandNull"); } }
	internal static string GuidCannotBeEmpty { get { return Get ("GuidCannotBeEmpty"); } }
	internal static string HandleFreed { get { return Get ("HandleFreed"); } }
	internal static string HandleFreedBeforeInitialized { get { return Get ("HandleFreedBeforeInitialized"); } }
	internal static string IncorrectValueType (object p0, object p1) { return Get ("IncorrectValueType", p0, p1); }
	internal static string InitialMetadataCannotBeDeleted (object p0) { return Get ("InitialMetadataCannotBeDeleted", new object[] { p0 }); }
	internal static string InstanceCollisionDefault { get { return Get ("InstanceCollisionDefault"); } }
	internal static string InstanceCollisionSpecific (object p0) { return Get ("InstanceCollisionSpecific", new object[] { p0 }); }
	internal static string InstanceCompleteDefault { get { return Get ("InstanceCompleteDefault"); } }
	internal static string InstanceCompleteSpecific (object p0) { return Get ("InstanceCompleteSpecific", new object[] { p0 }); }
	internal static string InstanceHandleConflictDefault { get { return Get ("InstanceHandleConflictDefault"); } }
	internal static string InstanceHandleConflictSpecific (object p0) { return Get ("InstanceHandleConflictSpecific", new object[] { p0 }); }
	internal static string InstanceKeyRequiresValidGuid { get { return Get ("InstanceKeyRequiresValidGuid"); } }
	internal static string InstanceLockLostDefault { get { return Get ("InstanceLockLostDefault"); } }
	internal static string InstanceLockLostSpecific (object p0) { return Get ("InstanceLockLostSpecific", new object[] { p0 }); }
	internal static string InstanceNotReadyDefault { get { return Get ("InstanceNotReadyDefault"); } }
	internal static string InstanceNotReadySpecific (object p0) { return Get ("InstanceNotReadySpecific", new object[] { p0 }); }
	internal static string InstanceOperationRequiresInstance { get { return Get ("InstanceOperationRequiresInstance"); } }
	internal static string InstanceOperationRequiresLock { get { return Get ("InstanceOperationRequiresLock"); } }
	internal static string InstanceOperationRequiresNotCompleted { get { return Get ("InstanceOperationRequiresNotCompleted"); } }
	internal static string InstanceOperationRequiresNotUninitialized { get { return Get ("InstanceOperationRequiresNotUninitialized"); } }
	internal static string InstanceOperationRequiresOwner { get { return Get ("InstanceOperationRequiresOwner"); } }
	internal static string InstanceOwnerDefault { get { return Get ("InstanceOwnerDefault"); } }
	internal static string InstanceOwnerSpecific (object p0) { return Get ("InstanceOwnerSpecific", new object[] { p0 }); }
	internal static string InstanceRequired { get { return Get ("InstanceRequired"); } }
	internal static string InstanceStoreBoundSameVersionTwice { get { return Get ("InstanceStoreBoundSameVersionTwice"); } }
	internal static string InvalidInstanceState { get { return Get ("InvalidInstanceState"); } }
	internal static string InvalidKeyArgument { get { return Get ("InvalidKeyArgument"); } }
	internal static string InvalidLockToken { get { return Get ("InvalidLockToken"); } }
	internal static string KeyAlreadyAssociated { get { return Get ("KeyAlreadyAssociated"); } }
	internal static string KeyAlreadyCompleted { get { return Get ("KeyAlreadyCompleted"); } }
	internal static string KeyAlreadyUnassociated { get { return Get ("KeyAlreadyUnassociated"); } }
	internal static string KeyCollisionDefault { get { return Get ("KeyCollisionDefault"); } }
	internal static string KeyCollisionSpecific (object p0, object p1, object p2) { return Get ("KeyCollisionSpecific", p0, p1, p2); }
	internal static string KeyCollisionSpecificKeyOnly (object p0) { return Get ("KeyCollisionSpecificKeyOnly", new object[] { p0 }); }
	internal static string KeyCompleteDefault { get { return Get ("KeyCompleteDefault"); } }
	internal static string KeyCompleteSpecific (object p0) { return Get ("KeyCompleteSpecific", new object[] { p0 }); }
	internal static string KeyNotAssociated { get { return Get ("KeyNotAssociated"); } }
	internal static string KeyNotCompleted { get { return Get ("KeyNotCompleted"); } }
	internal static string KeyNotReadyDefault { get { return Get ("KeyNotReadyDefault"); } }
	internal static string KeyNotReadySpecific (object p0) { return Get ("KeyNotReadySpecific", new object[] { p0 }); }
	internal static string LoadOpAssociateKeysCannotContainLookupKey { get { return Get ("LoadOpAssociateKeysCannotContainLookupKey"); } }
	internal static string LoadOpFreeKeyRequiresAcceptUninitialized { get { return Get ("LoadOpFreeKeyRequiresAcceptUninitialized"); } }
	internal static string LoadOpKeyMustBeValid { get { return Get ("LoadOpKeyMustBeValid"); } }
	internal static string LoadedWriteOnlyValue { get { return Get ("LoadedWriteOnlyValue"); } }
	internal static string MayBindLockCommandShouldValidateOwner { get { return Get ("MayBindLockCommandShouldValidateOwner"); } }
	internal static string MetadataCannotContainNullKey { get { return Get ("MetadataCannotContainNullKey"); } }
	internal static string MetadataCannotContainNullValue (object p0) { return Get ("MetadataCannotContainNullValue", new object[] { p0 }); }
	internal static string MustSetTransactionOnFirstCall { get { return Get ("MustSetTransactionOnFirstCall"); } }
	internal static string NameCollisionOnCollect (object p0, object p1) { return Get ("NameCollisionOnCollect", p0, p1); }
	internal static string NameCollisionOnMap (object p0, object p1) { return Get ("NameCollisionOnMap", p0, p1); }
	internal static string NullAssignedToValueType (object p0) { return Get ("NullAssignedToValueType", new object[] { p0 }); }
	internal static string OnCancelRequestedThrew { get { return Get ("OnCancelRequestedThrew"); } }
	internal static string OnFreeInstanceHandleThrew { get { return Get ("OnFreeInstanceHandleThrew"); } }
	internal static string OutsideInstanceExecutionScope (object p0) { return Get ("OutsideInstanceExecutionScope", new object[] { p0 }); }
	internal static string OutsideTransactionalCommand (object p0) { return Get ("OutsideTransactionalCommand", new object[] { p0 }); }
	internal static string OwnerBelongsToWrongStore { get { return Get ("OwnerBelongsToWrongStore"); } }
	internal static string OwnerRequired { get { return Get ("OwnerRequired"); } }
	internal static string PersistencePipelineAbortThrew (object p0) { return Get ("PersistencePipelineAbortThrew", new object[] { p0 }); }
	internal static string ProviderDoesNotSupportCommand (object p0) { return Get ("ProviderDoesNotSupportCommand", new object[] { p0 }); }
	internal static string StoreReportedConflictingLockTokens { get { return Get ("StoreReportedConflictingLockTokens"); } }
	internal static string TimedOutWaitingForLockResolution { get { return Get ("TimedOutWaitingForLockResolution"); } }
	internal static string TransactionInDoubtNonHost { get { return Get ("TransactionInDoubtNonHost"); } }
	internal static string TransactionRolledBackNonHost { get { return Get ("TransactionRolledBackNonHost"); } }
	internal static string TryCommandCannotExecuteSubCommandsAndReduce { get { return Get ("TryCommandCannotExecuteSubCommandsAndReduce"); } }
	internal static string UninitializedCannotHaveData { get { return Get ("UninitializedCannotHaveData"); } }
	internal static string ValidateUnlockInstance { get { return Get ("ValidateUnlockInstance"); } }
	internal static string WaitAlreadyInProgress { get { return Get ("WaitAlreadyInProgress"); } }
	internal static string WaitForEventsTimedOut (object p0) { return Get ("WaitForEventsTimedOut", new object[] { p0 }); }
}
