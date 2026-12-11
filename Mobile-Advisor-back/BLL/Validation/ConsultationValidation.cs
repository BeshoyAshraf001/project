using BLL.Common;
using BLL.DTOs.MobileAdvisor;
using DAL.Entities;
using DAL.Enums.Consultations;
using DAL.Enums.Payments;
using Microsoft.AspNetCore.Http;

namespace BLL.Validation;

/// <summary>
/// Validation helpers for consultation requests and operations.
/// </summary>
public static class ConsultationValidation
{
    /// <summary>
    /// Validates create Request as part of the consultation Validation workflow.
    /// </summary>
    public static ServiceResponse<ConsultationDto>? ValidateCreateRequest(
        CreateConsultationRequestDto dto,
        int maxPhotosPerRequest,
        out ConsultationType consultationType,
        out List<IFormFile> photos
    )
    {
        photos = [];
        if (!Enum.TryParse<ConsultationType>(dto.Type, true, out consultationType))
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.InvalidConsultationTypeUseNewUsedOrGeneral
            );

        if (consultationType is ConsultationType.New or ConsultationType.Used && !dto.Budget.HasValue)
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.BudgetOrAskingPriceIsRequired
            );

        if (dto.Budget.HasValue)
        {
            if (dto.Budget.Value <= 0 || dto.Budget.Value > 100_000_000m)
                return ServiceResponse<ConsultationDto>.Failure(
                    ServiceResponseStatusCodes.BadRequest,
                    ServiceResponseMessages.BudgetMustBeGreaterThan0AndNoMoreThan100000000
                );
            var budgetError = CommonValidation.RequireNonNegative<ConsultationDto>(
                dto.Budget.Value,
                "Budget or price cannot be negative."
            );
            if (budgetError is not null)
                return budgetError;
        }

        if (consultationType == ConsultationType.General && string.IsNullOrWhiteSpace(dto.Question))
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.QuestionIsRequiredForGeneralConsultations
            );

        if (consultationType == ConsultationType.General && dto.Question!.Trim().Length > 4000)
            return ServiceResponse<ConsultationDto>.Failure(ServiceResponseStatusCodes.BadRequest, ServiceResponseMessages.QuestionCannotExceed4000Characters);

        if (consultationType == ConsultationType.Used && string.IsNullOrWhiteSpace(dto.Model))
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.PhoneModelIsRequired
            );

        if (dto.Model?.Trim().Length > 100)
            return ServiceResponse<ConsultationDto>.Failure(ServiceResponseStatusCodes.BadRequest, ServiceResponseMessages.PhoneModelCannotExceed100Characters);
        if (dto.Condition?.Length > 2000)
            return ServiceResponse<ConsultationDto>.Failure(ServiceResponseStatusCodes.BadRequest, ServiceResponseMessages.ConditionCannotExceed2000Characters);
        if (dto.Requirements?.Length > 2000)
            return ServiceResponse<ConsultationDto>.Failure(ServiceResponseStatusCodes.BadRequest, ServiceResponseMessages.RequirementsCannotExceed2000Characters);

        photos = dto.Photos?.Where(f => f is { Length: > 0 }).ToList() ?? [];
        if (consultationType == ConsultationType.Used && photos.Count == 0)
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.AtLeast1PhotoIsRequiredForUsedPhoneEvaluation
            );

        if (photos.Count > maxPhotosPerRequest)
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.MaximumPhotosAllowed(maxPhotosPerRequest)
            );

        return null;
    }

    /// <summary>
    /// Validates photo File as part of the consultation Validation workflow.
    /// </summary>
    public static ServiceResponse<ConsultationDto>? ValidatePhotoFile(
        IFormFile file,
        IReadOnlySet<string> allowedContentTypes,
        IReadOnlySet<string> allowedExtensions,
        long maxFileSizeBytes
    )
    {
        var ext = Path.GetExtension(file.FileName);
        if (!allowedContentTypes.Contains(file.ContentType) || !allowedExtensions.Contains(ext))
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.OnlyJPEGPNGAndWebPImagesAreAllowed
            );

        if (file.Length > maxFileSizeBytes)
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.EachPhotoMustBe5MBOrLess
            );

        return null;
    }

    public static ServiceResponse<T>? RequireConsultation<T>(
        Consultation? consultation,
        string message = ServiceResponseMessages.ConsultationNotFound
    ) =>
        consultation is null
            ? ServiceResponse<T>.Failure(ServiceResponseStatusCodes.NotFound, message)
            : null;

    /// <summary>
    /// Executes the require Expert operation for consultation Validation.
    /// </summary>
    public static ServiceResponse<ConsultationDto>? RequireExpert(ExpertProfile? expert) =>
        expert is null
            ? ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ApprovedExpertNotFound
            )
            : null;

    /// <summary>
    /// Executes the require Assigned Expert operation for consultation Validation.
    /// </summary>
    public static ServiceResponse<ConsultationDto>? RequireAssignedExpert(
        Consultation consultation,
        string expertUserId,
        string message
    ) =>
        consultation.Expert?.UserId == expertUserId
            ? null
            : ServiceResponse<ConsultationDto>.Failure(ServiceResponseStatusCodes.Forbidden, message);

    /// <summary>
    /// Validates send Message as part of the consultation Validation workflow.
    /// </summary>
    public static ServiceResponse<MessageDto>? ValidateSendMessage(
        Consultation? consultation,
        string userId,
        out bool isCustomer
    )
    {
        isCustomer = false;
        var notFound = RequireConsultation<MessageDto>(consultation);
        if (notFound is not null)
            return notFound;

        isCustomer = consultation!.CustomerId == userId;
        var isExpert = consultation.Expert?.UserId == userId;

        if (!isCustomer && !isExpert)
            return ServiceResponse<MessageDto>.Failure(
                ServiceResponseStatusCodes.Forbidden,
                ServiceResponseMessages.OnlyConsultationParticipantsCanSendMessages
            );

        if (consultation.Status is not (ConsultationStatus.InProgress or ConsultationStatus.AwaitingCustomerCompletion))
            return ServiceResponse<MessageDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.CannotSendMessageForConsultationStatus(consultation.Status)
            );

        if (
            consultation.AgreedPrice > 0
            && !consultation.Payments.Any(p => p.Status == PaymentStatus.Succeeded)
        )
            return ServiceResponse<MessageDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.PaymentMustBeConfirmedBeforeMessaging
            );

        return null;
    }

    /// <summary>
    /// Validates rating as part of the consultation Validation workflow.
    /// </summary>
    public static ServiceResponse<RatingDto>? ValidateRating(Consultation? consultation)
    {
        var notFound = RequireConsultation<RatingDto>(consultation);
        if (notFound is not null)
            return notFound;

        if (consultation!.Status != ConsultationStatus.Completed)
            return ServiceResponse<RatingDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.YouCanOnlyRateACompletedConsultation
            );

        if (consultation.Review is not null)
            return ServiceResponse<RatingDto>.Failure(
                ServiceResponseStatusCodes.Conflict,
                ServiceResponseMessages.ThisConsultationHasAlreadyBeenRated
            );

        if (consultation.ExpertId is null)
            return ServiceResponse<RatingDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.NoExpertIsAssignedToThisConsultation
            );

        return null;
    }
}
