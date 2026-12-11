using Microsoft.AspNetCore.Http;

namespace BLL.Common;

/// <summary>
/// Central catalog of HTTP status codes and error messages used by failed service responses.
/// </summary>
public static class ServiceResponseMessages
{
    /// <summary>
    /// Stable error message used when the SpecialtyCodeAlreadyExists failure occurs.
    /// </summary>
    public const string SpecialtyCodeAlreadyExists = "Specialty code already exists.";

    /// <summary>
    /// Stable error message used when the InvalidReportStatus failure occurs.
    /// </summary>
    public const string InvalidReportStatus = "Invalid report status.";

    /// <summary>
    /// Stable error message used when the EmailAddressIsRequired failure occurs.
    /// </summary>
    public const string EmailAddressIsRequired = "Email address is required.";

    /// <summary>
    /// Stable error message used when the InvalidEmailAddressFormat failure occurs.
    /// </summary>
    public const string InvalidEmailAddressFormat = "Invalid email address format.";

    /// <summary>
    /// Stable error message used when the PasswordIsRequired failure occurs.
    /// </summary>
    public const string PasswordIsRequired = "Password is required.";

    /// <summary>
    /// Stable error message used when the PasswordCannotExceed128Characters failure occurs.
    /// </summary>
    public const string PasswordCannotExceed128Characters = "Password cannot exceed 128 characters.";

    /// <summary>
    /// Stable error message used when the EmailIsAlreadyRegistered failure occurs.
    /// </summary>
    public const string EmailIsAlreadyRegistered = "Email is already registered.";

    /// <summary>
    /// Stable error message used when the RoleMustBeCustomerOrExpert failure occurs.
    /// </summary>
    public const string RoleMustBeCustomerOrExpert = "Role must be Customer or Expert.";

    /// <summary>
    /// Stable error message used when the InvalidEmailOrPassword failure occurs.
    /// </summary>
    public const string InvalidEmailOrPassword = "Invalid email or password.";

    /// <summary>
    /// Stable error message used when the ThisAccountHasBeenSuspended failure occurs.
    /// </summary>
    public const string ThisAccountHasBeenSuspended = "This account has been suspended.";

    /// <summary>
    /// Stable error message used when the AccountIsLockedOutDueToMultipleFailedLoginAttempts failure occurs.
    /// </summary>
    public const string AccountIsLockedOutDueToMultipleFailedLoginAttempts = "Account is locked out due to multiple failed login attempts.";

    /// <summary>
    /// Stable error message used when the UserSignInIsNotPermitted failure occurs.
    /// </summary>
    public const string UserSignInIsNotPermitted = "User sign-in is not permitted.";

    /// <summary>
    /// Stable error message used when the InvalidConsultationTypeUseNewUsedOrGeneral failure occurs.
    /// </summary>
    public const string InvalidConsultationTypeUseNewUsedOrGeneral = "Invalid consultation type. Use new, used, or general.";

    /// <summary>
    /// Stable error message used when the BudgetOrAskingPriceIsRequired failure occurs.
    /// </summary>
    public const string BudgetOrAskingPriceIsRequired = "Budget or asking price is required.";

    /// <summary>
    /// Stable error message used when the BudgetMustBeGreaterThan0AndNoMoreThan100000000 failure occurs.
    /// </summary>
    public const string BudgetMustBeGreaterThan0AndNoMoreThan100000000 = "Budget must be greater than 0 and no more than 100,000,000.";

    /// <summary>
    /// Stable error message used when the QuestionIsRequiredForGeneralConsultations failure occurs.
    /// </summary>
    public const string QuestionIsRequiredForGeneralConsultations = "Question is required for general consultations.";

    /// <summary>
    /// Stable error message used when the QuestionCannotExceed4000Characters failure occurs.
    /// </summary>
    public const string QuestionCannotExceed4000Characters = "Question cannot exceed 4,000 characters.";

    /// <summary>
    /// Stable error message used when the PhoneModelIsRequired failure occurs.
    /// </summary>
    public const string PhoneModelIsRequired = "Phone model is required.";

    /// <summary>
    /// Stable error message used when the PhoneModelCannotExceed100Characters failure occurs.
    /// </summary>
    public const string PhoneModelCannotExceed100Characters = "Phone model cannot exceed 100 characters.";

    /// <summary>
    /// Stable error message used when the ConditionCannotExceed2000Characters failure occurs.
    /// </summary>
    public const string ConditionCannotExceed2000Characters = "Condition cannot exceed 2,000 characters.";

    /// <summary>
    /// Stable error message used when the RequirementsCannotExceed2000Characters failure occurs.
    /// </summary>
    public const string RequirementsCannotExceed2000Characters = "Requirements cannot exceed 2,000 characters.";

    /// <summary>
    /// Stable error message used when the AtLeast1PhotoIsRequiredForUsedPhoneEvaluation failure occurs.
    /// </summary>
    public const string AtLeast1PhotoIsRequiredForUsedPhoneEvaluation = "At least 1 photo is required for used phone evaluation.";

    /// <summary>
    /// Stable error message used when the OnlyJPEGPNGAndWebPImagesAreAllowed failure occurs.
    /// </summary>
    public const string OnlyJPEGPNGAndWebPImagesAreAllowed = "Only JPEG, PNG, and WebP images are allowed.";

    /// <summary>
    /// Stable error message used when the EachPhotoMustBe5MBOrLess failure occurs.
    /// </summary>
    public const string EachPhotoMustBe5MBOrLess = "Each photo must be 5 MB or less.";

    /// <summary>
    /// Stable error message used when the ApprovedExpertNotFound failure occurs.
    /// </summary>
    public const string ApprovedExpertNotFound = "Approved expert not found.";

    /// <summary>
    /// Stable error message used when the OnlyConsultationParticipantsCanSendMessages failure occurs.
    /// </summary>
    public const string OnlyConsultationParticipantsCanSendMessages = "Only consultation participants can send messages.";

    /// <summary>
    /// Stable error message used when the YouCanOnlyRateACompletedConsultation failure occurs.
    /// </summary>
    public const string YouCanOnlyRateACompletedConsultation = "You can only rate a completed consultation.";

    /// <summary>
    /// Stable error message used when the ThisConsultationHasAlreadyBeenRated failure occurs.
    /// </summary>
    public const string ThisConsultationHasAlreadyBeenRated = "This consultation has already been rated.";

    /// <summary>
    /// Stable error message used when the NoExpertIsAssignedToThisConsultation failure occurs.
    /// </summary>
    public const string NoExpertIsAssignedToThisConsultation = "No expert is assigned to this consultation.";

    /// <summary>
    /// Stable error message used when the FirstNameMustBe2100CharactersAndLastNameMustBe50CharactersOrFewer failure occurs.
    /// </summary>
    public const string FirstNameMustBe2100CharactersAndLastNameMustBe50CharactersOrFewer = "First name must be 2-100 characters and last name must be 50 characters or fewer.";

    /// <summary>
    /// Stable error message used when the UserNotFound failure occurs.
    /// </summary>
    public const string UserNotFound = "User not found.";

    /// <summary>
    /// Stable error message used when the PaymobSettingsAreNotConfigured failure occurs.
    /// </summary>
    public const string PaymobSettingsAreNotConfigured = "Paymob settings are not configured.";

    /// <summary>
    /// Stable error message used when the FailedToAuthenticateWithPaymob failure occurs.
    /// </summary>
    public const string FailedToAuthenticateWithPaymob = "Failed to authenticate with Paymob.";

    /// <summary>
    /// Stable error message used when the FailedToRegisterOrderWithPaymob failure occurs.
    /// </summary>
    public const string FailedToRegisterOrderWithPaymob = "Failed to register order with Paymob.";

    /// <summary>
    /// Stable error message used when the FailedToGeneratePaymentKeyFromPaymob failure occurs.
    /// </summary>
    public const string FailedToGeneratePaymentKeyFromPaymob = "Failed to generate payment key from Paymob.";

    /// <summary>
    /// Stable error message used when the AnUnexpectedErrorOccurredWhileInitiatingPayment failure occurs.
    /// </summary>
    public const string AnUnexpectedErrorOccurredWhileInitiatingPayment = "An unexpected error occurred while initiating payment.";

    /// <summary>
    /// Stable error message used when the ExpertNotFound failure occurs.
    /// </summary>
    public const string ExpertNotFound = "Expert not found.";

    /// <summary>
    /// Stable error message used when the ReporterNotFound failure occurs.
    /// </summary>
    public const string ReporterNotFound = "Reporter not found.";

    /// <summary>
    /// Stable error message used when the ReportNotFound failure occurs.
    /// </summary>
    public const string ReportNotFound = "Report not found.";

    /// <summary>
    /// Stable error message used when the ReviewNotFound failure occurs.
    /// </summary>
    public const string ReviewNotFound = "Review not found.";

    /// <summary>
    /// Stable error message used when the ThisRequestHasAlreadyBeenAssignedOrReviewed failure occurs.
    /// </summary>
    public const string ThisRequestHasAlreadyBeenAssignedOrReviewed = "This request has already been assigned or reviewed.";

    /// <summary>
    /// Stable error message used when the YouDoNotHaveAccessToThisConsultation failure occurs.
    /// </summary>
    public const string YouDoNotHaveAccessToThisConsultation = "You do not have access to this consultation.";

    /// <summary>
    /// Stable error message used when the ConsultationNotFound failure occurs.
    /// </summary>
    public const string ConsultationNotFound = "Consultation not found.";

    /// <summary>
    /// Stable error message used when the AccessToAttachmentDenied failure occurs.
    /// </summary>
    public const string AccessToAttachmentDenied = "Access to attachment denied.";

    /// <summary>
    /// Stable error message used when the AttachmentNotFound failure occurs.
    /// </summary>
    public const string AttachmentNotFound = "Attachment not found.";

    /// <summary>
    /// Stable error message used when the AttachmentFileIsMissing failure occurs.
    /// </summary>
    public const string AttachmentFileIsMissing = "Attachment file is missing.";

    /// <summary>
    /// Stable error message used when the ThisRequestIsNotAwaitingExpertReview failure occurs.
    /// </summary>
    public const string ThisRequestIsNotAwaitingExpertReview = "This request is not awaiting expert review.";

    /// <summary>
    /// Stable error message used when the PriceCannotBeNegative failure occurs.
    /// </summary>
    public const string PriceCannotBeNegative = "Price cannot be negative.";

    /// <summary>
    /// Stable error message used when the TheExpertMustAcceptTheRequestBeforePriceApproval failure occurs.
    /// </summary>
    public const string TheExpertMustAcceptTheRequestBeforePriceApproval = "The expert must accept the request before price approval.";

    /// <summary>
    /// Stable error message used when the AccessToMessagesDenied failure occurs.
    /// </summary>
    public const string AccessToMessagesDenied = "Access to messages denied.";

    /// <summary>
    /// Stable error message used when the NotAuthorizedToCompleteThisConsultation failure occurs.
    /// </summary>
    public const string NotAuthorizedToCompleteThisConsultation = "Not authorized to complete this consultation.";

    /// <summary>
    /// Stable error message used when the OnlyInProgressConsultationsCanBeCompleted failure occurs.
    /// </summary>
    public const string OnlyInProgressConsultationsCanBeCompleted = "Only in-progress consultations can be completed.";

    /// <summary>
    /// Stable error message used when the NotAuthorizedToCancelThisConsultation failure occurs.
    /// </summary>
    public const string NotAuthorizedToCancelThisConsultation = "Not authorized to cancel this consultation.";

    /// <summary>
    /// Stable error message used when the ThisConsultationCanNoLongerBeCancelled failure occurs.
    /// </summary>
    public const string ThisConsultationCanNoLongerBeCancelled = "This consultation can no longer be cancelled.";

    /// <summary>
    /// Stable error message used when the ExpertProfileNotFound failure occurs.
    /// </summary>
    public const string ExpertProfileNotFound = "Expert profile not found.";

    /// <summary>
    /// Stable error message used when the OneOrMorePhonesAreNotFoundOrArchived failure occurs.
    /// </summary>
    public const string OneOrMorePhonesAreNotFoundOrArchived = "One or more phones are not found or archived.";

    /// <summary>
    /// Stable error message used when the PhoneNotFound failure occurs.
    /// </summary>
    public const string PhoneNotFound = "Phone not found.";

    /// <summary>
    /// Builds the error message when a role identifier does not resolve to an existing role.
    /// </summary>
    public static string RoleNotFound(object roleId) => $"Role with ID '{roleId}' was not found.";

    /// <summary>
    /// Builds the conflict message when a role name is already in use.
    /// </summary>
    public static string RoleAlreadyExists(object roleName) => $"Role '{roleName}' already exists.";

    /// <summary>
    /// Builds the error message when a user identifier does not resolve to an existing user.
    /// </summary>
    public static string UserIdNotFound(object userId) => $"User with ID '{userId}' was not found.";

    /// <summary>
    /// Builds the conflict message when an email address is already registered to another user.
    /// </summary>
    public static string EmailAlreadyRegisteredToAnotherUser(object email) =>
        $"Email '{email}' is already registered to another user.";

    /// <summary>
    /// Builds the error message when the requested role does not exist.
    /// </summary>
    public static string RoleDoesNotExist(object roleName) => $"Role '{roleName}' does not exist.";

    /// <summary>
    /// Builds the conflict message when a user already has the requested role.
    /// </summary>
    public static string UserAlreadyInRole(object roleName) => $"User is already in role '{roleName}'.";

    /// <summary>
    /// Builds the error message when a user is not assigned to the requested role.
    /// </summary>
    public static string UserNotAssignedToRole(object roleName) =>
        $"User is not assigned to role '{roleName}'.";

    /// <summary>
    /// Builds the validation message when a request exceeds the configured photo limit.
    /// </summary>
    public static string MaximumPhotosAllowed(int maxPhotosPerRequest) =>
        $"Maximum {maxPhotosPerRequest} photos are allowed.";

    /// <summary>
    /// Builds the error message describing why messaging is unavailable for a consultation.
    /// </summary>
    public static string CannotSendMessageForConsultationStatus(object status) =>
        $"Cannot send messages while consultation status is {status}.";

    /// <summary>
    /// Explains that paid consultation messaging is unavailable until payment confirmation.
    /// </summary>
    public const string PaymentMustBeConfirmedBeforeMessaging =
        "Chat is available after the payment is confirmed.";

    /// <summary>
    /// Stable error message used when an expert CV file is missing from the upload request.
    /// </summary>
    public const string CvFileIsRequired = "CV file is required.";

    /// <summary>
    /// Stable error message used when an uploaded expert CV has an unsupported format.
    /// </summary>
    public const string OnlyPdfDocAndDocxCvsAreAllowed =
        "Only PDF, DOC, and DOCX CV files are allowed.";

    /// <summary>
    /// Stable error message used when an uploaded expert CV exceeds the size limit.
    /// </summary>
    public const string CvMustBe10MBOrLess = "CV file must be 10 MB or less.";

    /// <summary>
    /// Stable error message used when an expert profile does not have a CV attached.
    /// </summary>
    public const string CvNotFound = "Expert CV was not found.";

    /// <summary>
    /// Stable error message used when the stored CV file cannot be found on disk.
    /// </summary>
    public const string CvFileIsMissing = "CV file is missing.";

    /// <summary>
    /// Stable error message used when filtering expert applications with an invalid approval status.
    /// </summary>
    public const string InvalidExpertApprovalStatus = "Invalid expert approval status.";

    /// <summary>
    /// Stable error message used when an expert rejection reason exceeds the maximum length.
    /// </summary>
    public const string RejectionReasonCannotExceed1000Characters =
        "Rejection reason cannot exceed 1,000 characters.";
}

/// <summary>
/// Named aliases for HTTP statuses used when a service operation fails.
/// </summary>
public static class ServiceResponseStatusCodes
{
    public const int BadRequest = StatusCodes.Status400BadRequest;
    public const int Unauthorized = StatusCodes.Status401Unauthorized;
    public const int Forbidden = StatusCodes.Status403Forbidden;
    public const int NotFound = StatusCodes.Status404NotFound;
    public const int Conflict = StatusCodes.Status409Conflict;
    public const int InternalServerError = StatusCodes.Status500InternalServerError;
    public const int BadGateway = StatusCodes.Status502BadGateway;
}
