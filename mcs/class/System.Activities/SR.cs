// Generated from the .resx file of the same name; see its header for the origin of the texts.

using System.Globalization;
using System.Resources;

namespace System.Activities
{
	static class SR
	{
		static ResourceManager manager;

		internal static CultureInfo Culture { get; set; }

		internal static ResourceManager ResourceManager {
			get { return manager ?? (manager = new ResourceManager ("System.Activities.SR", typeof (SR).Assembly)); }
		}

		static string Get (string name)
		{
			return ResourceManager.GetString (name, Culture);
		}

		static string Get (string name, params object[] args)
		{
			return string.Format (Culture, ResourceManager.GetString (name, Culture), args);
		}

		internal static string AECDisposed { get { return Get ("AECDisposed"); } }
		internal static string AECForPropertiesHasBeenDisposed { get { return Get ("AECForPropertiesHasBeenDisposed"); } }
		internal static string AbortInstanceOnTransactionFailureDoesNotMatch { get { return Get ("AbortInstanceOnTransactionFailureDoesNotMatch"); } }
		internal static string AbortingDueToDynamicUpdateFailure { get { return Get ("AbortingDueToDynamicUpdateFailure"); } }
		internal static string AbortingDueToInstanceTimeout { get { return Get ("AbortingDueToInstanceTimeout"); } }
		internal static string AbortingDueToLoadFailure { get { return Get ("AbortingDueToLoadFailure"); } }
		internal static string AbortingDueToVersionMismatch { get { return Get ("AbortingDueToVersionMismatch"); } }
		internal static string ActivityBlockingUpdate (object p0, object p1) { return Get ("ActivityBlockingUpdate", p0, p1); }
		internal static string ActivityCannotBeReferenced (object p0, object p1, object p2, object p3) { return Get ("ActivityCannotBeReferenced", p0, p1, p2, p3); }
		internal static string ActivityCannotBeReferencedWithoutTarget (object p0, object p1, object p2) { return Get ("ActivityCannotBeReferencedWithoutTarget", p0, p1, p2); }
		internal static string ActivityCannotReferenceItself (object p0) { return Get ("ActivityCannotReferenceItself", new object[] { p0 }); }
		internal static string ActivityDelegateCannotBeReferenced (object p0, object p1, object p2, object p3) { return Get ("ActivityDelegateCannotBeReferenced", p0, p1, p2, p3); }
		internal static string ActivityDelegateCannotBeReferencedNoHandler (object p0, object p1, object p2) { return Get ("ActivityDelegateCannotBeReferencedNoHandler", p0, p1, p2); }
		internal static string ActivityDelegateCannotBeReferencedWithoutTarget (object p0, object p1, object p2) { return Get ("ActivityDelegateCannotBeReferencedWithoutTarget", p0, p1, p2); }
		internal static string ActivityDelegateCannotBeReferencedWithoutTargetNoHandler (object p0, object p1) { return Get ("ActivityDelegateCannotBeReferencedWithoutTargetNoHandler", p0, p1); }
		internal static string ActivityDelegateHandlersMustBeDeclarations (object p0, object p1, object p2) { return Get ("ActivityDelegateHandlersMustBeDeclarations", p0, p1, p2); }
		internal static string ActivityDelegateOwnerMissing (object p0) { return Get ("ActivityDelegateOwnerMissing", new object[] { p0 }); }
		internal static string ActivityHasNoImplementation (object p0) { return Get ("ActivityHasNoImplementation", new object[] { p0 }); }
		internal static string ActivityInstanceFixupFailed { get { return Get ("ActivityInstanceFixupFailed"); } }
		internal static string ActivityIsNotRoot { get { return Get ("ActivityIsNotRoot"); } }
		internal static string ActivityIsUncached { get { return Get ("ActivityIsUncached"); } }
		internal static string ActivityNotFound (object p0) { return Get ("ActivityNotFound", new object[] { p0 }); }
		internal static string ActivityNotPartOfThisTree (object p0, object p1) { return Get ("ActivityNotPartOfThisTree", p0, p1); }
		internal static string ActivityPropertyMustBeSet (object p0, object p1) { return Get ("ActivityPropertyMustBeSet", p0, p1); }
		internal static string ActivityPropertyRequiresName (object p0) { return Get ("ActivityPropertyRequiresName", new object[] { p0 }); }
		internal static string ActivityPropertyRequiresType (object p0) { return Get ("ActivityPropertyRequiresType", new object[] { p0 }); }
		internal static string ActivityTypeMismatch (object p0, object p1) { return Get ("ActivityTypeMismatch", p0, p1); }
		internal static string ActivityXamlServiceLineString { get { return Get ("ActivityXamlServiceLineString"); } }
		internal static string ActivityXamlServicesCompilationFailed (object p0) { return Get ("ActivityXamlServicesCompilationFailed", new object[] { p0 }); }
		internal static string ActivityXamlServicesRequiresActivity (object p0) { return Get ("ActivityXamlServicesRequiresActivity", new object[] { p0 }); }
		internal static string AddMatchActivityNewAndOldParentMismatch (object p0, object p1, object p2, object p3) { return Get ("AddMatchActivityNewAndOldParentMismatch", p0, p1, p2, p3); }
		internal static string AddMatchActivityNewParentMismatch (object p0, object p1, object p2) { return Get ("AddMatchActivityNewParentMismatch", p0, p1, p2); }
		internal static string AddMatchActivityPrivateChild (object p0) { return Get ("AddMatchActivityPrivateChild", new object[] { p0 }); }
		internal static string AddMatchVariableNewAndOldParentMismatch (object p0, object p1, object p2, object p3) { return Get ("AddMatchVariableNewAndOldParentMismatch", p0, p1, p2, p3); }
		internal static string AddMatchVariableNewParentMismatch (object p0, object p1, object p2) { return Get ("AddMatchVariableNewParentMismatch", p0, p1, p2); }
		internal static string AddMatchVariablePrivateChild (object p0) { return Get ("AddMatchVariablePrivateChild", new object[] { p0 }); }
		internal static string AddMatchVariableSignatureMismatch (object p0, object p1, object p2, object p3, object p4, object p5, object p6) { return Get ("AddMatchVariableSignatureMismatch", p0, p1, p2, p3, p4, p5, p6); }
		internal static string AddValidationErrorMustBeCalledFromConstraint (object p0) { return Get ("AddValidationErrorMustBeCalledFromConstraint", new object[] { p0 }); }
		internal static string AddedIdleArgumentBlockDU (object p0, object p1) { return Get ("AddedIdleArgumentBlockDU", p0, p1); }
		internal static string AddedIdleExpressionBlockDU { get { return Get ("AddedIdleExpressionBlockDU"); } }
		internal static string AddedIdleVariableDefaultBlockDU (object p0, object p1) { return Get ("AddedIdleVariableDefaultBlockDU", p0, p1); }
		internal static string AmbiguousVBVariableReference (object p0) { return Get ("AmbiguousVBVariableReference", new object[] { p0 }); }
		internal static string ArgumentAlreadyInUse (object p0, object p1, object p2) { return Get ("ArgumentAlreadyInUse", p0, p1, p2); }
		internal static string ArgumentDirectionMismatch (object p0, object p1, object p2) { return Get ("ArgumentDirectionMismatch", p0, p1, p2); }
		internal static string ArgumentDoesNotExistInEnvironment (object p0) { return Get ("ArgumentDoesNotExistInEnvironment", new object[] { p0 }); }
		internal static string ArgumentIsAddedMoreThanOnce (object p0, object p1) { return Get ("ArgumentIsAddedMoreThanOnce", p0, p1); }
		internal static string ArgumentLocationExpressionTypeMismatch (object p0, object p1) { return Get ("ArgumentLocationExpressionTypeMismatch", p0, p1); }
		internal static string ArgumentMustbePropertyofWorkflowElement { get { return Get ("ArgumentMustbePropertyofWorkflowElement"); } }
		internal static string ArgumentNameRequired { get { return Get ("ArgumentNameRequired"); } }
		internal static string ArgumentNotFound (object p0) { return Get ("ArgumentNotFound", new object[] { p0 }); }
		internal static string ArgumentNotInTree (object p0) { return Get ("ArgumentNotInTree", new object[] { p0 }); }
		internal static string ArgumentNumberRequiresTheSameAsParameterNumber (object p0) { return Get ("ArgumentNumberRequiresTheSameAsParameterNumber", new object[] { p0 }); }
		internal static string ArgumentRequired (object p0, object p1) { return Get ("ArgumentRequired", p0, p1); }
		internal static string ArgumentTypeMismatch (object p0, object p1, object p2) { return Get ("ArgumentTypeMismatch", p0, p1, p2); }
		internal static string ArgumentTypeMustBeCompatible (object p0, object p1, object p2) { return Get ("ArgumentTypeMustBeCompatible", p0, p1, p2); }
		internal static string ArgumentValueExpressionTypeMismatch (object p0, object p1) { return Get ("ArgumentValueExpressionTypeMismatch", p0, p1); }
		internal static string AssemblyReferenceIsImmutable { get { return Get ("AssemblyReferenceIsImmutable"); } }
		internal static string BadWorkflowIdentityFormat { get { return Get ("BadWorkflowIdentityFormat"); } }
		internal static string BeforeInitializeComponentXBTExtensionResourceNotFound { get { return Get ("BeforeInitializeComponentXBTExtensionResourceNotFound"); } }
		internal static string BeginExecuteMustNotReturnANullAsyncResult { get { return Get ("BeginExecuteMustNotReturnANullAsyncResult"); } }
		internal static string BeginExecuteMustUseProvidedStateAsAsyncResultState { get { return Get ("BeginExecuteMustUseProvidedStateAsAsyncResultState"); } }
		internal static string BinaryExpressionActivityRequiresArgument (object p0, object p1, object p2) { return Get ("BinaryExpressionActivityRequiresArgument", p0, p1, p2); }
		internal static string BlockedUpdateInsideActivityUpdateByUserError { get { return Get ("BlockedUpdateInsideActivityUpdateByUserError"); } }
		internal static string BlockedUpdateInsideActivityUpdateError { get { return Get ("BlockedUpdateInsideActivityUpdateError"); } }
		internal static string BookmarkAlreadyExists (object p0) { return Get ("BookmarkAlreadyExists", new object[] { p0 }); }
		internal static string BookmarkNotRegistered (object p0) { return Get ("BookmarkNotRegistered", new object[] { p0 }); }
		internal static string BookmarkScopeAlreadyInitialized { get { return Get ("BookmarkScopeAlreadyInitialized"); } }
		internal static string BookmarkScopeHasBookmarks { get { return Get ("BookmarkScopeHasBookmarks"); } }
		internal static string BookmarkScopeNotRegisteredForInitialize { get { return Get ("BookmarkScopeNotRegisteredForInitialize"); } }
		internal static string BookmarkScopeNotRegisteredForUnregister { get { return Get ("BookmarkScopeNotRegisteredForUnregister"); } }
		internal static string BookmarkScopeWithIdAlreadyExists (object p0) { return Get ("BookmarkScopeWithIdAlreadyExists", new object[] { p0 }); }
		internal static string BookmarkScopesRequireKeys { get { return Get ("BookmarkScopesRequireKeys"); } }
		internal static string BookmarksOnlyResumableWhileIdle { get { return Get ("BookmarksOnlyResumableWhileIdle"); } }
		internal static string CallbackExceptionFromHostAbort (object p0) { return Get ("CallbackExceptionFromHostAbort", new object[] { p0 }); }
		internal static string CallbackExceptionFromHostGetExtension (object p0) { return Get ("CallbackExceptionFromHostGetExtension", new object[] { p0 }); }
		internal static string CanInduceIdleActivityInArgumentExpression (object p0, object p1, object p2) { return Get ("CanInduceIdleActivityInArgumentExpression", p0, p1, p2); }
		internal static string CanInduceIdleNotSpecified (object p0) { return Get ("CanInduceIdleNotSpecified", new object[] { p0 }); }
		internal static string CanNotFindSymbolResolverInWorkflowInstanceExtensions { get { return Get ("CanNotFindSymbolResolverInWorkflowInstanceExtensions"); } }
		internal static string CanOnlyAbortDirectChildren { get { return Get ("CanOnlyAbortDirectChildren"); } }
		internal static string CanOnlyCancelDirectChildren { get { return Get ("CanOnlyCancelDirectChildren"); } }
		internal static string CanOnlyGetOwnedArguments (object p0, object p1, object p2) { return Get ("CanOnlyGetOwnedArguments", p0, p1, p2); }
		internal static string CanOnlyScheduleDirectChildren (object p0, object p1, object p2) { return Get ("CanOnlyScheduleDirectChildren", p0, p1, p2); }
		internal static string CancellationHandlerFatalException (object p0) { return Get ("CancellationHandlerFatalException", new object[] { p0 }); }
		internal static string CannotAddHandlesUpdateError { get { return Get ("CannotAddHandlesUpdateError"); } }
		internal static string CannotAddOrRemoveWithChildren { get { return Get ("CannotAddOrRemoveWithChildren"); } }
		internal static string CannotChangeAbortInstanceFlagAfterPropertyRegistration { get { return Get ("CannotChangeAbortInstanceFlagAfterPropertyRegistration"); } }
		internal static string CannotChangeMatchesInImplementation { get { return Get ("CannotChangeMatchesInImplementation"); } }
		internal static string CannotCompleteRuntimeOwnedTransaction { get { return Get ("CannotCompleteRuntimeOwnedTransaction"); } }
		internal static string CannotCreateOwnerWithoutIdentity { get { return Get ("CannotCreateOwnerWithoutIdentity"); } }
		internal static string CannotDereferenceNull (object p0) { return Get ("CannotDereferenceNull", new object[] { p0 }); }
		internal static string CannotGenerateSchemaForXmlSerializable (object p0) { return Get ("CannotGenerateSchemaForXmlSerializable", new object[] { p0 }); }
		internal static string CannotMoveChildAcrossDifferentFlowNodeTypes { get { return Get ("CannotMoveChildAcrossDifferentFlowNodeTypes"); } }
		internal static string CannotNestTransactionScopeWhenAmbientHandleIsSuppressed (object p0) { return Get ("CannotNestTransactionScopeWhenAmbientHandleIsSuppressed", new object[] { p0 }); }
		internal static string CannotPerformOperationFromHandlerThread { get { return Get ("CannotPerformOperationFromHandlerThread"); } }
		internal static string CannotPerformOperationOnHandle { get { return Get ("CannotPerformOperationOnHandle"); } }
		internal static string CannotPersistInsideNoPersist { get { return Get ("CannotPersistInsideNoPersist"); } }
		internal static string CannotPropagateExceptionWhileCanceling (object p0, object p1) { return Get ("CannotPropagateExceptionWhileCanceling", p0, p1); }
		internal static string CannotRemoveExecutingActivityUpdateError (object p0, object p1) { return Get ("CannotRemoveExecutingActivityUpdateError", p0, p1); }
		internal static string CannotResetPropertyInDataContext { get { return Get ("CannotResetPropertyInDataContext"); } }
		internal static string CannotSaveOriginalValueForActivity { get { return Get ("CannotSaveOriginalValueForActivity"); } }
		internal static string CannotSaveOriginalValueForNewActivity (object p0) { return Get ("CannotSaveOriginalValueForNewActivity", new object[] { p0 }); }
		internal static string CannotSaveOriginalValuesForReferencedChildren { get { return Get ("CannotSaveOriginalValuesForReferencedChildren"); } }
		internal static string CannotScheduleChildrenWhileEnteringIsolation { get { return Get ("CannotScheduleChildrenWhileEnteringIsolation"); } }
		internal static string CannotSerializeExpression (object p0) { return Get ("CannotSerializeExpression", new object[] { p0 }); }
		internal static string CannotSetRuntimeTransactionInNoPersist { get { return Get ("CannotSetRuntimeTransactionInNoPersist"); } }
		internal static string CannotSetValueToLocation (object p0, object p1, object p2) { return Get ("CannotSetValueToLocation", p0, p1, p2); }
		internal static string CannotSuppressAlreadyRegisteredHandle { get { return Get ("CannotSuppressAlreadyRegisteredHandle"); } }
		internal static string CannotUnregisterDefaultBookmarkScope { get { return Get ("CannotUnregisterDefaultBookmarkScope"); } }
		internal static string CannotUnregisterNullBookmarkScope { get { return Get ("CannotUnregisterNullBookmarkScope"); } }
		internal static string CannotUpdateEnvironmentInTheMiddleOfResolvingArguments { get { return Get ("CannotUpdateEnvironmentInTheMiddleOfResolvingArguments"); } }
		internal static string CannotUpdateEnvironmentInTheMiddleOfResolvingVariables { get { return Get ("CannotUpdateEnvironmentInTheMiddleOfResolvingVariables"); } }
		internal static string CannotUseInputsWithLoad { get { return Get ("CannotUseInputsWithLoad"); } }
		internal static string CannotValidateNullObject (object p0, object p1) { return Get ("CannotValidateNullObject", p0, p1); }
		internal static string CatchOrFinallyExpected (object p0) { return Get ("CatchOrFinallyExpected", new object[] { p0 }); }
		internal static string ChangeConditionalTransitionToUnconditionalBlockDU { get { return Get ("ChangeConditionalTransitionToUnconditionalBlockDU"); } }
		internal static string ChangeTransitionTypeDuringTransitioningBlockDU { get { return Get ("ChangeTransitionTypeDuringTransitioningBlockDU"); } }
		internal static string ChangingTriggerOrUseOriginalConditionActionBlockDU { get { return Get ("ChangingTriggerOrUseOriginalConditionActionBlockDU"); } }
		internal static string CollectionActivityRequiresCollection (object p0) { return Get ("CollectionActivityRequiresCollection", new object[] { p0 }); }
		internal static string ColumnNumberTooLarge (object p0) { return Get ("ColumnNumberTooLarge", new object[] { p0 }); }
		internal static string CompensableActivityAlreadyConfirmedOrCompensated { get { return Get ("CompensableActivityAlreadyConfirmedOrCompensated"); } }
		internal static string CompensableActivityInsideTransactionScopeActivity { get { return Get ("CompensableActivityInsideTransactionScopeActivity"); } }
		internal static string CompensateWithNoTargetConstraint { get { return Get ("CompensateWithNoTargetConstraint"); } }
		internal static string CompensateWithoutCompensableActivity (object p0) { return Get ("CompensateWithoutCompensableActivity", new object[] { p0 }); }
		internal static string CompensationHandlerFatalException (object p0) { return Get ("CompensationHandlerFatalException", new object[] { p0 }); }
		internal static string CompiledExpressionsActivityException (object p0, object p1, object p2) { return Get ("CompiledExpressionsActivityException", p0, p1, p2); }
		internal static string CompiledExpressionsCacheMetadataException (object p0, object p1) { return Get ("CompiledExpressionsCacheMetadataException", p0, p1); }
		internal static string CompiledExpressionsDuplicateName (object p0) { return Get ("CompiledExpressionsDuplicateName", new object[] { p0 }); }
		internal static string CompiledExpressionsIgnoringInvalidIdentifierVariable (object p0) { return Get ("CompiledExpressionsIgnoringInvalidIdentifierVariable", new object[] { p0 }); }
		internal static string CompiledExpressionsIgnoringUnnamedVariable { get { return Get ("CompiledExpressionsIgnoringUnnamedVariable"); } }
		internal static string CompiledExpressionsNoCompiledRoot (object p0) { return Get ("CompiledExpressionsNoCompiledRoot", new object[] { p0 }); }
		internal static string CompiledLocationReferenceGetLocation { get { return Get ("CompiledLocationReferenceGetLocation"); } }
		internal static string CompilerError { get { return Get ("CompilerError"); } }
		internal static string CompilerErrorSpecificExpression (object p0, object p1) { return Get ("CompilerErrorSpecificExpression", p0, p1); }
		internal static string ConfirmWithNoTargetConstraint { get { return Get ("ConfirmWithNoTargetConstraint"); } }
		internal static string ConfirmWithoutCompensableActivity (object p0) { return Get ("ConfirmWithoutCompensableActivity", new object[] { p0 }); }
		internal static string ConfirmationHandlerFatalException (object p0) { return Get ("ConfirmationHandlerFatalException", new object[] { p0 }); }
		internal static string ConstVariableCannotBeSet { get { return Get ("ConstVariableCannotBeSet"); } }
		internal static string ConstructorInfoNotFound (object p0) { return Get ("ConstructorInfoNotFound", new object[] { p0 }); }
		internal static string ControllerInvalidBeforeInitialize { get { return Get ("ControllerInvalidBeforeInitialize"); } }
		internal static string ConvertVariableToValueExpressionFailed (object p0, object p1) { return Get ("ConvertVariableToValueExpressionFailed", p0, p1); }
		internal static string CopyToIndexOutOfRange { get { return Get ("CopyToIndexOutOfRange"); } }
		internal static string CopyToNotEnoughSpaceInArray { get { return Get ("CopyToNotEnoughSpaceInArray"); } }
		internal static string CopyToRankMustBeOne { get { return Get ("CopyToRankMustBeOne"); } }
		internal static string CreateBookmarkScopeFailed { get { return Get ("CreateBookmarkScopeFailed"); } }
		internal static string DUActivityTypeMismatch (object p0, object p1) { return Get ("DUActivityTypeMismatch", p0, p1); }
		internal static string DUActivityTypeMismatchRuntime { get { return Get ("DUActivityTypeMismatchRuntime"); } }
		internal static string DUDisallowIfCannotFindingMatchingCondition { get { return Get ("DUDisallowIfCannotFindingMatchingCondition"); } }
		internal static string DUTriggerOrConditionChangedDuringTransitioning { get { return Get ("DUTriggerOrConditionChangedDuringTransitioning"); } }
		internal static string DebugInfoCannotEvaluateExpression (object p0) { return Get ("DebugInfoCannotEvaluateExpression", new object[] { p0 }); }
		internal static string DebugInfoNotSkipArgumentResolution { get { return Get ("DebugInfoNotSkipArgumentResolution"); } }
		internal static string DebugInstrumentationFailed (object p0) { return Get ("DebugInstrumentationFailed", new object[] { p0 }); }
		internal static string DebugSymbolChecksumValueInvalid { get { return Get ("DebugSymbolChecksumValueInvalid"); } }
		internal static string DefaultAbortReason { get { return Get ("DefaultAbortReason"); } }
		internal static string DefaultCancelationRequiresCancelHasBeenRequested { get { return Get ("DefaultCancelationRequiresCancelHasBeenRequested"); } }
		internal static string DefaultInvalidWorkflowExceptionMessage { get { return Get ("DefaultInvalidWorkflowExceptionMessage"); } }
		internal static string DefaultWorkflowApplicationExceptionMessage { get { return Get ("DefaultWorkflowApplicationExceptionMessage"); } }
		internal static string DelegateArgumentAlreadyInUseOnActivity (object p0, object p1, object p2) { return Get ("DelegateArgumentAlreadyInUseOnActivity", p0, p1, p2); }
		internal static string DelegateArgumentChangeBlockDU { get { return Get ("DelegateArgumentChangeBlockDU"); } }
		internal static string DelegateArgumentDoesNotExist (object p0) { return Get ("DelegateArgumentDoesNotExist", new object[] { p0 }); }
		internal static string DelegateArgumentMustBeReferenced (object p0) { return Get ("DelegateArgumentMustBeReferenced", new object[] { p0 }); }
		internal static string DelegateArgumentMustBeSet { get { return Get ("DelegateArgumentMustBeSet"); } }
		internal static string DelegateArgumentNotVisible (object p0) { return Get ("DelegateArgumentNotVisible", new object[] { p0 }); }
		internal static string DelegateArgumentTypeInvalid (object p0, object p1, object p2) { return Get ("DelegateArgumentTypeInvalid", p0, p1, p2); }
		internal static string DelegateHandlersCannotBeScheduledDirectly (object p0, object p1) { return Get ("DelegateHandlersCannotBeScheduledDirectly", p0, p1); }
		internal static string DelegateInArgumentTypeMismatch (object p0, object p1, object p2) { return Get ("DelegateInArgumentTypeMismatch", p0, p1, p2); }
		internal static string DelegateOutArgumentTypeMismatch (object p0, object p1, object p2) { return Get ("DelegateOutArgumentTypeMismatch", p0, p1, p2); }
		internal static string DelegateParameterDirectionalityMismatch (object p0, object p1, object p2) { return Get ("DelegateParameterDirectionalityMismatch", p0, p1, p2); }
		internal static string DoNotSupportArrayIndexerOnNonArrayType (object p0) { return Get ("DoNotSupportArrayIndexerOnNonArrayType", new object[] { p0 }); }
		internal static string DoNotSupportArrayIndexerReferenceWithDifferentArrayTypeAndResultType (object p0, object p1) { return Get ("DoNotSupportArrayIndexerReferenceWithDifferentArrayTypeAndResultType", p0, p1); }
		internal static string DoNotSupportArrayIndexerValueWithIncompatibleArrayTypeAndResultType (object p0, object p1) { return Get ("DoNotSupportArrayIndexerValueWithIncompatibleArrayTypeAndResultType", p0, p1); }
		internal static string DoNotSupportArrayIndexerWithNonIntIndex (object p0) { return Get ("DoNotSupportArrayIndexerWithNonIntIndex", new object[] { p0 }); }
		internal static string DoWhileRequiresCondition (object p0) { return Get ("DoWhileRequiresCondition", new object[] { p0 }); }
		internal static string DuplicateCatchClause (object p0) { return Get ("DuplicateCatchClause", new object[] { p0 }); }
		internal static string DuplicateEvaluationOrderValues (object p0, object p1) { return Get ("DuplicateEvaluationOrderValues", p0, p1); }
		internal static string DuplicateInstrumentation (object p0) { return Get ("DuplicateInstrumentation", new object[] { p0 }); }
		internal static string DuplicateMethodFound (object p0, object p1, object p2, object p3) { return Get ("DuplicateMethodFound", p0, p1, p2, p3); }
		internal static string DuplicateOriginActivityActivity (object p0, object p1, object p2) { return Get ("DuplicateOriginActivityActivity", p0, p1, p2); }
		internal static string DuplicateOriginActivityVariable (object p0, object p1, object p2) { return Get ("DuplicateOriginActivityVariable", p0, p1, p2); }
		internal static string DuplicateOriginVariableVariable (object p0, object p1, object p2) { return Get ("DuplicateOriginVariableVariable", p0, p1, p2); }
		internal static string DurationIsNegative (object p0) { return Get ("DurationIsNegative", new object[] { p0 }); }
		internal static string DynamicActivityDuplicatePropertyDetected (object p0) { return Get ("DynamicActivityDuplicatePropertyDetected", new object[] { p0 }); }
		internal static string DynamicActivityMultipleExpressionLanguages (object p0) { return Get ("DynamicActivityMultipleExpressionLanguages", new object[] { p0 }); }
		internal static string EmptyGuidOnDeserializedInstance { get { return Get ("EmptyGuidOnDeserializedInstance"); } }
		internal static string EmptyIdReturnedFromHost (object p0) { return Get ("EmptyIdReturnedFromHost", new object[] { p0 }); }
		internal static string EnvironmentDisposed { get { return Get ("EnvironmentDisposed"); } }
		internal static string ErrorExtractingValuesForLambdaRewrite (object p0, object p1, object p2) { return Get ("ErrorExtractingValuesForLambdaRewrite", p0, p1, p2); }
		internal static string ErrorsEncounteredWhileProcessingTree { get { return Get ("ErrorsEncounteredWhileProcessingTree"); } }
		internal static string ExclusiveHandleRegisterBookmarkScopeFailed { get { return Get ("ExclusiveHandleRegisterBookmarkScopeFailed"); } }
		internal static string ExclusiveHandleReinitializeFailed { get { return Get ("ExclusiveHandleReinitializeFailed"); } }
		internal static string ExecutionPropertyAlreadyDefined (object p0) { return Get ("ExecutionPropertyAlreadyDefined", new object[] { p0 }); }
		internal static string ExpressionRequiredForConversion { get { return Get ("ExpressionRequiredForConversion"); } }
		internal static string ExtensionsCannotBeModified { get { return Get ("ExtensionsCannotBeModified"); } }
		internal static string ExternalLocationsGetOnly { get { return Get ("ExternalLocationsGetOnly"); } }
		internal static string ExtraOverloadGroupPropertiesConfigured (object p0, object p1, object p2) { return Get ("ExtraOverloadGroupPropertiesConfigured", p0, p1, p2); }
		internal static string FaultContextNotFound (object p0) { return Get ("FaultContextNotFound", new object[] { p0 }); }
		internal static string FinalStateCannotHaveProperty (object p0, object p1) { return Get ("FinalStateCannotHaveProperty", p0, p1); }
		internal static string FinalStateCannotHaveTransition (object p0) { return Get ("FinalStateCannotHaveTransition", new object[] { p0 }); }
		internal static string FlowDecisionRequiresCondition (object p0) { return Get ("FlowDecisionRequiresCondition", new object[] { p0 }); }
		internal static string FlowNodeCannotBeShared (object p0, object p1) { return Get ("FlowNodeCannotBeShared", p0, p1); }
		internal static string FlowSwitchRequiresExpression (object p0) { return Get ("FlowSwitchRequiresExpression", new object[] { p0 }); }
		internal static string FlowchartContainsReferences { get { return Get ("FlowchartContainsReferences"); } }
		internal static string FlowchartContainsUnconnectedNodes (object p0) { return Get ("FlowchartContainsUnconnectedNodes", new object[] { p0 }); }
		internal static string FlowchartMissingStartNode (object p0) { return Get ("FlowchartMissingStartNode", new object[] { p0 }); }
		internal static string ForEachRequiresNonNullValues (object p0) { return Get ("ForEachRequiresNonNullValues", new object[] { p0 }); }
		internal static string GeneratedAndProvidedMapConflict { get { return Get ("GeneratedAndProvidedMapConflict"); } }
		internal static string GeneratedAndProvidedMapConflictRuntime { get { return Get ("GeneratedAndProvidedMapConflictRuntime"); } }
		internal static string GetLocationOnPublicAccessReference (object p0) { return Get ("GetLocationOnPublicAccessReference", new object[] { p0 }); }
		internal static string GetRunnableRequiresOwner { get { return Get ("GetRunnableRequiresOwner"); } }
		internal static string HandleInitializationContextDisposed { get { return Get ("HandleInitializationContextDisposed"); } }
		internal static string HandleNotInitialized { get { return Get ("HandleNotInitialized"); } }
		internal static string HostIdDoesNotMatchInstance (object p0, object p1) { return Get ("HostIdDoesNotMatchInstance", p0, p1); }
		internal static string ITextExpressionParameterMustBeActivity { get { return Get ("ITextExpressionParameterMustBeActivity"); } }
		internal static string IdNotFoundInWorkflow (object p0) { return Get ("IdNotFoundInWorkflow", new object[] { p0 }); }
		internal static string IdentityControlCharacter { get { return Get ("IdentityControlCharacter"); } }
		internal static string IdentityNameSemicolon { get { return Get ("IdentityNameSemicolon"); } }
		internal static string IdentityWhitespace { get { return Get ("IdentityWhitespace"); } }
		internal static string ImplementationVersionMismatch (object p0, object p1, object p2) { return Get ("ImplementationVersionMismatch", p0, p1, p2); }
		internal static string IncompatibleTypeForMultidimensionalArrayItemReference (object p0, object p1) { return Get ("IncompatibleTypeForMultidimensionalArrayItemReference", p0, p1); }
		internal static string IndicesAreNeeded (object p0, object p1) { return Get ("IndicesAreNeeded", p0, p1); }
		internal static string InitialStateCannotBeFinalState (object p0) { return Get ("InitialStateCannotBeFinalState", new object[] { p0 }); }
		internal static string InitialStateNotInStatesCollection (object p0) { return Get ("InitialStateNotInStatesCollection", new object[] { p0 }); }
		internal static string InitializationIncomplete { get { return Get ("InitializationIncomplete"); } }
		internal static string InlinedLocationReferenceOnlyAccessibleByOwner (object p0, object p1) { return Get ("InlinedLocationReferenceOnlyAccessibleByOwner", p0, p1); }
		internal static string InputParametersCountMismatch (object p0, object p1) { return Get ("InputParametersCountMismatch", p0, p1); }
		internal static string InputParametersMissing (object p0) { return Get ("InputParametersMissing", new object[] { p0 }); }
		internal static string InputParametersTypeMismatch (object p0, object p1) { return Get ("InputParametersTypeMismatch", p0, p1); }
		internal static string InstanceMethodCallRequiresTargetObject { get { return Get ("InstanceMethodCallRequiresTargetObject"); } }
		internal static string InstanceStoreDoesntMatchWorkflowApplication { get { return Get ("InstanceStoreDoesntMatchWorkflowApplication"); } }
		internal static string InstanceStoreHasDefaultOwner { get { return Get ("InstanceStoreHasDefaultOwner"); } }
		internal static string InstanceStoreRequiredToPersist { get { return Get ("InstanceStoreRequiredToPersist"); } }
		internal static string InternalConstraintException (object p0, object p1, object p2, object p3) { return Get ("InternalConstraintException", p0, p1, p2, p3); }
		internal static string InvalidActivityIdFormat { get { return Get ("InvalidActivityIdFormat"); } }
		internal static string InvalidActivityToBlockUpdate (object p0) { return Get ("InvalidActivityToBlockUpdate", new object[] { p0 }); }
		internal static string InvalidActivityToBlockUpdateServices (object p0) { return Get ("InvalidActivityToBlockUpdateServices", new object[] { p0 }); }
		internal static string InvalidCompensateActivityUsage (object p0) { return Get ("InvalidCompensateActivityUsage", new object[] { p0 }); }
		internal static string InvalidCompensationToken (object p0) { return Get ("InvalidCompensationToken", new object[] { p0 }); }
		internal static string InvalidConfirmActivityUsage (object p0) { return Get ("InvalidConfirmActivityUsage", new object[] { p0 }); }
		internal static string InvalidDynamicActivityProperty (object p0) { return Get ("InvalidDynamicActivityProperty", new object[] { p0 }); }
		internal static string InvalidEvaluationOrderValue { get { return Get ("InvalidEvaluationOrderValue"); } }
		internal static string InvalidExecutionCallback (object p0, object p1) { return Get ("InvalidExecutionCallback", p0, p1); }
		internal static string InvalidExpressionForLocation (object p0) { return Get ("InvalidExpressionForLocation", new object[] { p0 }); }
		internal static string InvalidExpressionProperty (object p0) { return Get ("InvalidExpressionProperty", new object[] { p0 }); }
		internal static string InvalidFileName (object p0) { return Get ("InvalidFileName", new object[] { p0 }); }
		internal static string InvalidGenericTypeInfo (object p0) { return Get ("InvalidGenericTypeInfo", new object[] { p0 }); }
		internal static string InvalidIdleAction { get { return Get ("InvalidIdleAction"); } }
		internal static string InvalidImplementationAsWorkflowRoot { get { return Get ("InvalidImplementationAsWorkflowRoot"); } }
		internal static string InvalidImplementationAsWorkflowRootForRuntimeState { get { return Get ("InvalidImplementationAsWorkflowRootForRuntimeState"); } }
		internal static string InvalidImplementationAsWorkflowRootForRuntimeStateBecauseArgumentsChanged { get { return Get ("InvalidImplementationAsWorkflowRootForRuntimeStateBecauseArgumentsChanged"); } }
		internal static string InvalidImplementationMap (object p0, object p1) { return Get ("InvalidImplementationMap", p0, p1); }
		internal static string InvalidImplementationMapAssociation (object p0) { return Get ("InvalidImplementationMapAssociation", new object[] { p0 }); }
		internal static string InvalidImplementationMapAssociationServices (object p0) { return Get ("InvalidImplementationMapAssociationServices", new object[] { p0 }); }
		internal static string InvalidImplementationMapRuntime { get { return Get ("InvalidImplementationMapRuntime"); } }
		internal static string InvalidLValueExpression { get { return Get ("InvalidLValueExpression"); } }
		internal static string InvalidLocationExpression { get { return Get ("InvalidLocationExpression"); } }
		internal static string InvalidMergeMap (object p0, object p1, object p2) { return Get ("InvalidMergeMap", p0, p1, p2); }
		internal static string InvalidMergeMapArgumentCount (object p0, object p1) { return Get ("InvalidMergeMapArgumentCount", p0, p1); }
		internal static string InvalidMergeMapArgumentsChanged { get { return Get ("InvalidMergeMapArgumentsChanged"); } }
		internal static string InvalidMergeMapEnvironmentCount (object p0, object p1, object p2, object p3, object p4, object p5) { return Get ("InvalidMergeMapEnvironmentCount", p0, p1, p2, p3, p4, p5); }
		internal static string InvalidMergeMapForImplementation (object p0, object p1) { return Get ("InvalidMergeMapForImplementation", p0, p1); }
		internal static string InvalidMergeMapMemberCount (object p0, object p1) { return Get ("InvalidMergeMapMemberCount", p0, p1); }
		internal static string InvalidOriginalWorkflowDefinitionForImplementationMapCreation { get { return Get ("InvalidOriginalWorkflowDefinitionForImplementationMapCreation"); } }
		internal static string InvalidParameterInfo (object p0, object p1) { return Get ("InvalidParameterInfo", p0, p1); }
		internal static string InvalidPrepareForRuntimeValidationSettings { get { return Get ("InvalidPrepareForRuntimeValidationSettings"); } }
		internal static string InvalidProperty (object p0) { return Get ("InvalidProperty", new object[] { p0 }); }
		internal static string InvalidPropertyType (object p0, object p1) { return Get ("InvalidPropertyType", p0, p1); }
		internal static string InvalidRootMergeMap (object p0, object p1) { return Get ("InvalidRootMergeMap", p0, p1); }
		internal static string InvalidRuntimeState { get { return Get ("InvalidRuntimeState"); } }
		internal static string InvalidSourceLocationColumn (object p0, object p1) { return Get ("InvalidSourceLocationColumn", p0, p1); }
		internal static string InvalidSourceLocationLineNumber (object p0, object p1) { return Get ("InvalidSourceLocationLineNumber", p0, p1); }
		internal static string InvalidTypeConverterUsage { get { return Get ("InvalidTypeConverterUsage"); } }
		internal static string InvalidUnhandledExceptionAction { get { return Get ("InvalidUnhandledExceptionAction"); } }
		internal static string InvalidUpdateMap (object p0) { return Get ("InvalidUpdateMap", new object[] { p0 }); }
		internal static string InvalidUpdatedWorkflowDefinitionForImplementationMapCreation { get { return Get ("InvalidUpdatedWorkflowDefinitionForImplementationMapCreation"); } }
		internal static string InvalidVisualBasicSettingsValue { get { return Get ("InvalidVisualBasicSettingsValue"); } }
		internal static string InvalidXamlMember (object p0) { return Get ("InvalidXamlMember", new object[] { p0 }); }
		internal static string IsolationLevelValidation { get { return Get ("IsolationLevelValidation"); } }
		internal static string LambdaExpressionReturnTypeInvalid { get { return Get ("LambdaExpressionReturnTypeInvalid"); } }
		internal static string LambdaExpressionTypeRequired { get { return Get ("LambdaExpressionTypeRequired"); } }
		internal static string LambdaNotXamlSerializable { get { return Get ("LambdaNotXamlSerializable"); } }
		internal static string LineNumberTooLarge (object p0) { return Get ("LineNumberTooLarge", new object[] { p0 }); }
		internal static string LiteralsMustBeValueTypesOrImmutableTypes (object p0, object p1) { return Get ("LiteralsMustBeValueTypesOrImmutableTypes", p0, p1); }
		internal static string LoadingWorkflowApplicationRequiresInstanceStore { get { return Get ("LoadingWorkflowApplicationRequiresInstanceStore"); } }
		internal static string LocationTypeMismatch (object p0, object p1, object p2) { return Get ("LocationTypeMismatch", p0, p1, p2); }
		internal static string MapEntryNotFound (object p0) { return Get ("MapEntryNotFound", new object[] { p0 }); }
		internal static string MarkCanceledOnlyCallableIfCancelRequested { get { return Get ("MarkCanceledOnlyCallableIfCancelRequested"); } }
		internal static string MemberCannotBeNull (object p0, object p1, object p2) { return Get ("MemberCannotBeNull", p0, p1, p2); }
		internal static string MemberIsReadOnly (object p0, object p1) { return Get ("MemberIsReadOnly", p0, p1); }
		internal static string MemberNotFound (object p0, object p1) { return Get ("MemberNotFound", p0, p1); }
		internal static string MemberNotSupportedByActivityXamlServices (object p0) { return Get ("MemberNotSupportedByActivityXamlServices", new object[] { p0 }); }
		internal static string MethodInfoRequired (object p0) { return Get ("MethodInfoRequired", new object[] { p0 }); }
		internal static string MethodNameRequired (object p0) { return Get ("MethodNameRequired", new object[] { p0 }); }
		internal static string MissingArgument (object p0, object p1) { return Get ("MissingArgument", p0, p1); }
		internal static string MissingNameProperty (object p0) { return Get ("MissingNameProperty", new object[] { p0 }); }
		internal static string MissingSetAccessorForIndexer (object p0, object p1) { return Get ("MissingSetAccessorForIndexer", p0, p1); }
		internal static string MovingActivitiesInStateBlockDU { get { return Get ("MovingActivitiesInStateBlockDU"); } }
		internal static string MultipleFlowNodesSharingSameChildBlockDU { get { return Get ("MultipleFlowNodesSharingSameChildBlockDU"); } }
		internal static string MultipleOverloadGroupsConfigured (object p0) { return Get ("MultipleOverloadGroupsConfigured", new object[] { p0 }); }
		internal static string MustCallPrepareBeforeFinalize { get { return Get ("MustCallPrepareBeforeFinalize"); } }
		internal static string MustMatchReferenceExpressionReturnType { get { return Get ("MustMatchReferenceExpressionReturnType"); } }
		internal static string NAUCDisposed { get { return Get ("NAUCDisposed"); } }
		internal static string NativeActivityUpdateInstanceThrewException (object p0) { return Get ("NativeActivityUpdateInstanceThrewException", new object[] { p0 }); }
		internal static string NewArrayBoundsRequiresIntegralArguments { get { return Get ("NewArrayBoundsRequiresIntegralArguments"); } }
		internal static string NewArrayRequiresArrayTypeAsResultType { get { return Get ("NewArrayRequiresArrayTypeAsResultType"); } }
		internal static string NoCAInSecondaryRoot { get { return Get ("NoCAInSecondaryRoot"); } }
		internal static string NoChangesMapQueryNotSupported { get { return Get ("NoChangesMapQueryNotSupported"); } }
		internal static string NoDynamicArgumentsInActivityDefinitionChange { get { return Get ("NoDynamicArgumentsInActivityDefinitionChange"); } }
		internal static string NoDynamicArgumentsInActivityDefinitionChangeRuntime { get { return Get ("NoDynamicArgumentsInActivityDefinitionChangeRuntime"); } }
		internal static string NoOutputLocationWasFound (object p0) { return Get ("NoOutputLocationWasFound", new object[] { p0 }); }
		internal static string NoOverloadGroupsAreConfigured { get { return Get ("NoOverloadGroupsAreConfigured"); } }
		internal static string NoPersistScopeCannotContainPersist (object p0, object p1) { return Get ("NoPersistScopeCannotContainPersist", p0, p1); }
		internal static string NoRunnableInstances { get { return Get ("NoRunnableInstances"); } }
		internal static string NoRuntimeTransactionExists { get { return Get ("NoRuntimeTransactionExists"); } }
		internal static string NullReferencedMemberAccess (object p0, object p1) { return Get ("NullReferencedMemberAccess", p0, p1); }
		internal static string OneOfTwoPropertiesMustBeSet (object p0, object p1, object p2, object p3) { return Get ("OneOfTwoPropertiesMustBeSet", p0, p1, p2, p3); }
		internal static string OnlyBookmarkOwnerCanRemove { get { return Get ("OnlyBookmarkOwnerCanRemove"); } }
		internal static string OnlyOneOperationPerActivity { get { return Get ("OnlyOneOperationPerActivity"); } }
		internal static string OnlyOneRequireTransactionContextAllowed { get { return Get ("OnlyOneRequireTransactionContextAllowed"); } }
		internal static string OnlySingleCastDelegatesAllowed { get { return Get ("OnlySingleCastDelegatesAllowed"); } }
		internal static string OperationAlreadyCompleted { get { return Get ("OperationAlreadyCompleted"); } }
		internal static string OriginCannotBeRuntimeIntrinsic (object p0) { return Get ("OriginCannotBeRuntimeIntrinsic", new object[] { p0 }); }
		internal static string OriginalActivityReusedInModifiedDefinition (object p0) { return Get ("OriginalActivityReusedInModifiedDefinition", new object[] { p0 }); }
		internal static string OriginalVariableReusedInModifiedDefinition (object p0) { return Get ("OriginalVariableReusedInModifiedDefinition", new object[] { p0 }); }
		internal static string OutOfIdSpaceIds { get { return Get ("OutOfIdSpaceIds"); } }
		internal static string OutOfInstanceIds { get { return Get ("OutOfInstanceIds"); } }
		internal static string OutOfInternalBookmarks { get { return Get ("OutOfInternalBookmarks"); } }
		internal static string OutOfRangeSourceLocationEndColumn (object p0) { return Get ("OutOfRangeSourceLocationEndColumn", new object[] { p0 }); }
		internal static string OutOfRangeSourceLocationEndLine (object p0) { return Get ("OutOfRangeSourceLocationEndLine", new object[] { p0 }); }
		internal static string OverloadGroupHasSubsets (object p0, object p1) { return Get ("OverloadGroupHasSubsets", p0, p1); }
		internal static string OverloadGroupsAreEquivalent (object p0) { return Get ("OverloadGroupsAreEquivalent", new object[] { p0 }); }
		internal static string OverloadingMethodMustBeStatic { get { return Get ("OverloadingMethodMustBeStatic"); } }
		internal static string ParallelForEachRequiresNonNullValues (object p0) { return Get ("ParallelForEachRequiresNonNullValues", new object[] { p0 }); }
		internal static string PauseWhenPersistableInvalidIfPersistable { get { return Get ("PauseWhenPersistableInvalidIfPersistable"); } }
		internal static string PickBranchRequiresTrigger (object p0) { return Get ("PickBranchRequiresTrigger", new object[] { p0 }); }
		internal static string PickBranchTriggerActionSwapped { get { return Get ("PickBranchTriggerActionSwapped"); } }
		internal static string PrepareForSerializationRequiresPersistability { get { return Get ("PrepareForSerializationRequiresPersistability"); } }
		internal static string PrivateMembersHaveChanged { get { return Get ("PrivateMembersHaveChanged"); } }
		internal static string PropertyMemberNotSupportedByActivityXamlServices (object p0) { return Get ("PropertyMemberNotSupportedByActivityXamlServices", new object[] { p0 }); }
		internal static string PropertyReadOnlyInWorkflowDataContext (object p0) { return Get ("PropertyReadOnlyInWorkflowDataContext", new object[] { p0 }); }
		internal static string PropertyReferenceNotFound (object p0) { return Get ("PropertyReferenceNotFound", new object[] { p0 }); }
		internal static string PublicChildrenChangeBlockDU { get { return Get ("PublicChildrenChangeBlockDU"); } }
		internal static string PublicMethodWithMatchingParameterDoesNotExist (object p0, object p1, object p2, object p3) { return Get ("PublicMethodWithMatchingParameterDoesNotExist", p0, p1, p2, p3); }
		internal static string PublicReferencesOnActivityRequiringArgumentResolution (object p0) { return Get ("PublicReferencesOnActivityRequiringArgumentResolution", new object[] { p0 }); }
		internal static string QueryActivityIsInImplementation (object p0) { return Get ("QueryActivityIsInImplementation", new object[] { p0 }); }
		internal static string QueryActivityIsNotInDefinition { get { return Get ("QueryActivityIsNotInDefinition"); } }
		internal static string QueryActivityIsPublic (object p0) { return Get ("QueryActivityIsPublic", new object[] { p0 }); }
		internal static string QueryVariableIsInImplementation (object p0) { return Get ("QueryVariableIsInImplementation", new object[] { p0 }); }
		internal static string QueryVariableIsNotInDefinition { get { return Get ("QueryVariableIsNotInDefinition"); } }
		internal static string QueryVariableIsNotPublic { get { return Get ("QueryVariableIsNotPublic"); } }
		internal static string QueryVariableIsPublic (object p0) { return Get ("QueryVariableIsPublic", new object[] { p0 }); }
		internal static string ReadAccessToWriteOnlyPublicReference (object p0) { return Get ("ReadAccessToWriteOnlyPublicReference", new object[] { p0 }); }
		internal static string ReadonlyPropertyCannotBeSet (object p0, object p1) { return Get ("ReadonlyPropertyCannotBeSet", p0, p1); }
		internal static string RegisteredBookmarkScopeRequired { get { return Get ("RegisteredBookmarkScopeRequired"); } }
		internal static string RemovingTransitionsBlockDU { get { return Get ("RemovingTransitionsBlockDU"); } }
		internal static string RequireExtensionOnlyAcceptsReferenceTypes (object p0) { return Get ("RequireExtensionOnlyAcceptsReferenceTypes", new object[] { p0 }); }
		internal static string RequiredArgumentValueNotSupplied (object p0) { return Get ("RequiredArgumentValueNotSupplied", new object[] { p0 }); }
		internal static string RequiredExtensionTypeNotFound (object p0) { return Get ("RequiredExtensionTypeNotFound", new object[] { p0 }); }
		internal static string ResultArgumentHasRequiredTypeAndDirection (object p0, object p1, object p2) { return Get ("ResultArgumentHasRequiredTypeAndDirection", p0, p1, p2); }
		internal static string ResultArgumentMustBeBoundToResultProperty { get { return Get ("ResultArgumentMustBeBoundToResultProperty"); } }
		internal static string ResultArgumentMustBeSpecificType (object p0) { return Get ("ResultArgumentMustBeSpecificType", new object[] { p0 }); }
		internal static string ResultCannotBeSetOnArgumentExpressions { get { return Get ("ResultCannotBeSetOnArgumentExpressions"); } }
		internal static string RethrowMustBeAPublicChild (object p0) { return Get ("RethrowMustBeAPublicChild", new object[] { p0 }); }
		internal static string RethrowNotInATryCatch (object p0) { return Get ("RethrowNotInATryCatch", new object[] { p0 }); }
		internal static string ReturnTypeIncompatible (object p0, object p1, object p2, object p3, object p4) { return Get ("ReturnTypeIncompatible", p0, p1, p2, p3, p4); }
		internal static string RootActivityAlreadyAssociatedWithInstance (object p0) { return Get ("RootActivityAlreadyAssociatedWithInstance", new object[] { p0 }); }
		internal static string RootActivityCannotBeReferenced (object p0, object p1) { return Get ("RootActivityCannotBeReferenced", p0, p1); }
		internal static string RootArgumentViolationsFound { get { return Get ("RootArgumentViolationsFound"); } }
		internal static string RootArgumentViolationsFoundNoInputs { get { return Get ("RootArgumentViolationsFoundNoInputs"); } }
		internal static string RuntimeArgumentBindingInvalid (object p0, object p1) { return Get ("RuntimeArgumentBindingInvalid", p0, p1); }
		internal static string RuntimeArgumentNotCreated { get { return Get ("RuntimeArgumentNotCreated"); } }
		internal static string RuntimeArgumentNotOpen (object p0) { return Get ("RuntimeArgumentNotOpen", new object[] { p0 }); }
		internal static string RuntimeDelegateArgumentDirectionIncorrect { get { return Get ("RuntimeDelegateArgumentDirectionIncorrect"); } }
		internal static string RuntimeDelegateArgumentTypeIncorrect { get { return Get ("RuntimeDelegateArgumentTypeIncorrect"); } }
		internal static string RuntimeOperationInProgress { get { return Get ("RuntimeOperationInProgress"); } }
		internal static string RuntimeRunning { get { return Get ("RuntimeRunning"); } }
		internal static string RuntimeTransactionAlreadyExists { get { return Get ("RuntimeTransactionAlreadyExists"); } }
		internal static string RuntimeTransactionHandleNotRegisteredAsExecutionProperty (object p0) { return Get ("RuntimeTransactionHandleNotRegisteredAsExecutionProperty", new object[] { p0 }); }
		internal static string RuntimeTransactionIsSuppressed { get { return Get ("RuntimeTransactionIsSuppressed"); } }
		internal static string SameUserStateUsedForMultipleInvokes { get { return Get ("SameUserStateUsedForMultipleInvokes"); } }
		internal static string SavingActivityToXamlNotSupported { get { return Get ("SavingActivityToXamlNotSupported"); } }
		internal static string SavingFuncToXamlNotSupported { get { return Get ("SavingFuncToXamlNotSupported"); } }
		internal static string SchemaContextFromBeforeInitializeComponentXBTExtensionCannotBeGeneric (object p0) { return Get ("SchemaContextFromBeforeInitializeComponentXBTExtensionCannotBeGeneric", new object[] { p0 }); }
		internal static string SchemaContextFromBeforeInitializeComponentXBTExtensionNotFound (object p0) { return Get ("SchemaContextFromBeforeInitializeComponentXBTExtensionNotFound", new object[] { p0 }); }
		internal static string SendNotSupported { get { return Get ("SendNotSupported"); } }
		internal static string SequenceDuplicateReferences { get { return Get ("SequenceDuplicateReferences"); } }
		internal static string SetupOrCleanupWorkflowThreadThrew { get { return Get ("SetupOrCleanupWorkflowThreadThrew"); } }
		internal static string SimpleStateMustHaveOneTransition (object p0) { return Get ("SimpleStateMustHaveOneTransition", new object[] { p0 }); }
		internal static string SpecialMethodNotFound (object p0, object p1) { return Get ("SpecialMethodNotFound", p0, p1); }
		internal static string StateCannotBeAddedTwice (object p0) { return Get ("StateCannotBeAddedTwice", new object[] { p0 }); }
		internal static string StateCannotBeSerialized (object p0) { return Get ("StateCannotBeSerialized", new object[] { p0 }); }
		internal static string StateMachineMustHaveInitialState (object p0) { return Get ("StateMachineMustHaveInitialState", new object[] { p0 }); }
		internal static string StateNotBelongToAnyParent (object p0, object p1) { return Get ("StateNotBelongToAnyParent", p0, p1); }
		internal static string SubexpressionResultWasNotVisible (object p0) { return Get ("SubexpressionResultWasNotVisible", new object[] { p0 }); }
		internal static string SubexpressionResultWasNull (object p0) { return Get ("SubexpressionResultWasNull", new object[] { p0 }); }
		internal static string SwitchCaseTypeMismatch (object p0, object p1) { return Get ("SwitchCaseTypeMismatch", p0, p1); }
		internal static string SymbolNamesMustBeUnique (object p0) { return Get ("SymbolNamesMustBeUnique", new object[] { p0 }); }
		internal static string SymbolResolverAlreadyExists { get { return Get ("SymbolResolverAlreadyExists"); } }
		internal static string SymbolResolverDoesNotHaveSymbol (object p0, object p1) { return Get ("SymbolResolverDoesNotHaveSymbol", p0, p1); }
		internal static string SymbolResolverMustBeSingleton { get { return Get ("SymbolResolverMustBeSingleton"); } }
		internal static string TargetTypeAndTargetObjectAreMutuallyExclusive (object p0, object p1) { return Get ("TargetTypeAndTargetObjectAreMutuallyExclusive", p0, p1); }
		internal static string TargetTypeCannotBeEnum (object p0, object p1) { return Get ("TargetTypeCannotBeEnum", p0, p1); }
		internal static string TargetTypeIsValueType (object p0, object p1) { return Get ("TargetTypeIsValueType", p0, p1); }
		internal static string TextExpressionCompilerActivityNameRequired { get { return Get ("TextExpressionCompilerActivityNameRequired"); } }
		internal static string TextExpressionCompilerActivityRequired { get { return Get ("TextExpressionCompilerActivityRequired"); } }
		internal static string TextExpressionCompilerLanguageRequired { get { return Get ("TextExpressionCompilerLanguageRequired"); } }
		internal static string TextExpressionCompilerNoCodebase (object p0) { return Get ("TextExpressionCompilerNoCodebase", new object[] { p0 }); }
		internal static string TextExpressionCompilerUnableToLoadAssembly (object p0) { return Get ("TextExpressionCompilerUnableToLoadAssembly", new object[] { p0 }); }
		internal static string TextExpressionMetadataRequiresCompilation (object p0) { return Get ("TextExpressionMetadataRequiresCompilation", new object[] { p0 }); }
		internal static string TimeoutOnOperation (object p0) { return Get ("TimeoutOnOperation", new object[] { p0 }); }
		internal static string TimerExtensionAlreadyAttached { get { return Get ("TimerExtensionAlreadyAttached"); } }
		internal static string TooManyViolationsForExceptionMessage { get { return Get ("TooManyViolationsForExceptionMessage"); } }
		internal static string TrackingRelatedWorkflowAbort { get { return Get ("TrackingRelatedWorkflowAbort"); } }
		internal static string TransitionCannotBeAddedTwice (object p0, object p1, object p2) { return Get ("TransitionCannotBeAddedTwice", p0, p1, p2); }
		internal static string TransitionTargetCannotBeNull (object p0, object p1) { return Get ("TransitionTargetCannotBeNull", p0, p1); }
		internal static string TriggerOrConditionIsReferenced { get { return Get ("TriggerOrConditionIsReferenced"); } }
		internal static string TryCatchInvalidStateForUpdate (object p0) { return Get ("TryCatchInvalidStateForUpdate", new object[] { p0 }); }
		internal static string TryLoadRequiresOwner { get { return Get ("TryLoadRequiresOwner"); } }
		internal static string TypeConverterHelperCacheAddFailed (object p0) { return Get ("TypeConverterHelperCacheAddFailed", new object[] { p0 }); }
		internal static string TypeMismatchForAssign (object p0, object p1, object p2) { return Get ("TypeMismatchForAssign", p0, p1, p2); }
		internal static string TypeMustbeValueType (object p0) { return Get ("TypeMustbeValueType", new object[] { p0 }); }
		internal static string UnInitializedRuntimeTransactionHandle { get { return Get ("UnInitializedRuntimeTransactionHandle"); } }
		internal static string UnableToLocateCompiledLocationContext (object p0) { return Get ("UnableToLocateCompiledLocationContext", new object[] { p0 }); }
		internal static string UnconditionalTransitionShouldNotShareNullTriggersWithOthers (object p0, object p1) { return Get ("UnconditionalTransitionShouldNotShareNullTriggersWithOthers", p0, p1); }
		internal static string UnconditionalTransitionShouldNotShareTriggersWithOthers (object p0, object p1, object p2) { return Get ("UnconditionalTransitionShouldNotShareTriggersWithOthers", p0, p1, p2); }
		internal static string UnexpectedExpressionNodeType (object p0, object p1) { return Get ("UnexpectedExpressionNodeType", p0, p1); }
		internal static string UnmatchedNoPersistExit { get { return Get ("UnmatchedNoPersistExit"); } }
		internal static string UnsupportedExpressionType (object p0) { return Get ("UnsupportedExpressionType", new object[] { p0 }); }
		internal static string UnsupportedLocationReferenceValue { get { return Get ("UnsupportedLocationReferenceValue"); } }
		internal static string UnsupportedMemberExpressionWithType (object p0) { return Get ("UnsupportedMemberExpressionWithType", new object[] { p0 }); }
		internal static string UnsupportedReferenceExpressionType (object p0) { return Get ("UnsupportedReferenceExpressionType", new object[] { p0 }); }
		internal static string UnusedInputArguments (object p0) { return Get ("UnusedInputArguments", new object[] { p0 }); }
		internal static string UpdateMapBuilderRequiredProperty (object p0) { return Get ("UpdateMapBuilderRequiredProperty", new object[] { p0 }); }
		internal static string VBExpressionTamperedSinceLastCompiled (object p0) { return Get ("VBExpressionTamperedSinceLastCompiled", new object[] { p0 }); }
		internal static string ValidationContextCannotBeNull (object p0, object p1) { return Get ("ValidationContextCannotBeNull", p0, p1); }
		internal static string ValidationErrorPrefixForHiddenActivity (object p0) { return Get ("ValidationErrorPrefixForHiddenActivity", new object[] { p0 }); }
		internal static string ValidationErrorPrefixForPublicActivityWithHiddenParent (object p0, object p1) { return Get ("ValidationErrorPrefixForPublicActivityWithHiddenParent", p0, p1); }
		internal static string ValueMustBeAssignableToType { get { return Get ("ValueMustBeAssignableToType"); } }
		internal static string VariableAlreadyInUseOnActivity (object p0, object p1, object p2) { return Get ("VariableAlreadyInUseOnActivity", p0, p1, p2); }
		internal static string VariableDoesNotExist (object p0) { return Get ("VariableDoesNotExist", new object[] { p0 }); }
		internal static string VariableExpressionTypeMismatch (object p0, object p1, object p2) { return Get ("VariableExpressionTypeMismatch", p0, p1, p2); }
		internal static string VariableIsReadOnly (object p0) { return Get ("VariableIsReadOnly", new object[] { p0 }); }
		internal static string VariableMustBeSet { get { return Get ("VariableMustBeSet"); } }
		internal static string VariableNotOpen (object p0, object p1) { return Get ("VariableNotOpen", p0, p1); }
		internal static string VariableNotVisible (object p0) { return Get ("VariableNotVisible", new object[] { p0 }); }
		internal static string VariableOnlyAccessibleAtScopeOfDeclaration (object p0, object p1) { return Get ("VariableOnlyAccessibleAtScopeOfDeclaration", p0, p1); }
		internal static string VariableOrArgumentAdditionToReferencedEnvironmentNoDUSupported { get { return Get ("VariableOrArgumentAdditionToReferencedEnvironmentNoDUSupported"); } }
		internal static string VariableOrArgumentDoesNotExist (object p0) { return Get ("VariableOrArgumentDoesNotExist", new object[] { p0 }); }
		internal static string VariableShouldBeOpen (object p0) { return Get ("VariableShouldBeOpen", new object[] { p0 }); }
		internal static string VariableTypeInvalid (object p0, object p1, object p2) { return Get ("VariableTypeInvalid", p0, p1, p2); }
		internal static string WDCDisposed { get { return Get ("WDCDisposed"); } }
		internal static string WhileRequiresCondition (object p0) { return Get ("WhileRequiresCondition", new object[] { p0 }); }
		internal static string WorkItemAbortedInstance { get { return Get ("WorkItemAbortedInstance"); } }
		internal static string WorkflowAbortedReason (object p0, object p1) { return Get ("WorkflowAbortedReason", p0, p1); }
		internal static string WorkflowApplicationAborted (object p0) { return Get ("WorkflowApplicationAborted", new object[] { p0 }); }
		internal static string WorkflowApplicationAlreadyHasId { get { return Get ("WorkflowApplicationAlreadyHasId"); } }
		internal static string WorkflowApplicationCompleted (object p0) { return Get ("WorkflowApplicationCompleted", new object[] { p0 }); }
		internal static string WorkflowApplicationInstanceAbandoned { get { return Get ("WorkflowApplicationInstanceAbandoned"); } }
		internal static string WorkflowApplicationInstanceLoaded { get { return Get ("WorkflowApplicationInstanceLoaded"); } }
		internal static string WorkflowApplicationTerminated (object p0) { return Get ("WorkflowApplicationTerminated", new object[] { p0 }); }
		internal static string WorkflowApplicationUnloaded (object p0) { return Get ("WorkflowApplicationUnloaded", new object[] { p0 }); }
		internal static string WorkflowIdentityNullHostId (object p0) { return Get ("WorkflowIdentityNullHostId", new object[] { p0 }); }
		internal static string WorkflowIdentityNullStateId (object p0) { return Get ("WorkflowIdentityNullStateId", new object[] { p0 }); }
		internal static string WorkflowIdentityStateIdHostIdMismatch (object p0, object p1) { return Get ("WorkflowIdentityStateIdHostIdMismatch", p0, p1); }
		internal static string WorkflowInstanceAborted (object p0) { return Get ("WorkflowInstanceAborted", new object[] { p0 }); }
		internal static string WorkflowInstanceIsReadOnly (object p0) { return Get ("WorkflowInstanceIsReadOnly", new object[] { p0 }); }
		internal static string WorkflowInstanceNotFoundInStore (object p0) { return Get ("WorkflowInstanceNotFoundInStore", new object[] { p0 }); }
		internal static string WorkflowTerminatedExceptionDefaultMessage { get { return Get ("WorkflowTerminatedExceptionDefaultMessage"); } }
		internal static string WriteAccessToReadOnlyPublicReference (object p0) { return Get ("WriteAccessToReadOnlyPublicReference", new object[] { p0 }); }
		internal static string WriteonlyPropertyCannotBeRead (object p0, object p1) { return Get ("WriteonlyPropertyCannotBeRead", p0, p1); }
		internal static string WrongCacheMetadataForCodeActivity { get { return Get ("WrongCacheMetadataForCodeActivity"); } }
		internal static string WrongCacheMetadataForNativeActivity { get { return Get ("WrongCacheMetadataForNativeActivity"); } }
		internal static string WrongEnvironmentCount (object p0, object p1, object p2, object p3, object p4, object p5, object p6, object p7, object p8) { return Get ("WrongEnvironmentCount", p0, p1, p2, p3, p4, p5, p6, p7, p8); }
		internal static string WrongMemberCount (object p0, object p1, object p2) { return Get ("WrongMemberCount", p0, p1, p2); }
		internal static string WrongNumberOfArgumentsForActivityDelegate { get { return Get ("WrongNumberOfArgumentsForActivityDelegate"); } }
		internal static string WrongOnCreateDynamicUpdateMapForNativeActivity { get { return Get ("WrongOnCreateDynamicUpdateMapForNativeActivity"); } }
		internal static string WrongOriginalEnvironmentCount (object p0, object p1, object p2, object p3, object p4, object p5, object p6) { return Get ("WrongOriginalEnvironmentCount", p0, p1, p2, p3, p4, p5, p6); }
		internal static string XamlBuildTaskResourceNotFound (object p0) { return Get ("XamlBuildTaskResourceNotFound", new object[] { p0 }); }
	}
}
