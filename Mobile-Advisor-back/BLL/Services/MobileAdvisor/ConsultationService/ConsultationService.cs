using BLL.Common;
using BLL.DTOs.MobileAdvisor;
using BLL.Validation;
using DAL.Data;
using DAL.Entities;
using DAL.Enums.Consultations;
using DAL.Enums.Experts;
using DAL.Enums.Payments;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace BLL.Services.MobileAdvisor.ConsultationService;

/// <summary>
/// Defines or implements the application operations for consultation Service, coordinating validation, business rules, and data access.
/// </summary>
public class ConsultationService(AppDbContext dbContext, IConsultationAttachmentStorage attachmentStorage) : IConsultationService
{
    private static readonly HashSet<string> AllowedContentTypes = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        "image/jpeg",
        "image/jpg",
        "image/png",
        "image/webp",
    };
    private static readonly HashSet<string> AllowedExtensions = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp",
    };
    private const long MaxFileSizeBytes = 5 * 1024 * 1024;
    private const int MaxPhotosPerRequest = 5;

    /// <summary>
    /// Creates request Async as part of the consultation Service workflow.
    /// </summary>
    public async Task<ServiceResponse<ConsultationDto>> CreateRequestAsync(
        string customerId,
        CreateConsultationRequestDto dto
    )
    {
        var validationError = ConsultationValidation.ValidateCreateRequest(
            dto,
            MaxPhotosPerRequest,
            out var consultationType,
            out var photos
        );
        if (validationError is not null)
            return validationError;

        foreach (var file in photos)
        {
            var photoError = ConsultationValidation.ValidatePhotoFile(
                file,
                AllowedContentTypes,
                AllowedExtensions,
                MaxFileSizeBytes
            );
            if (photoError is not null)
                return photoError;
        }

        var consultation = new Consultation
        {
            CustomerId = customerId,
            Type = consultationType,
            Model = dto.Model?.Trim(),
            BudgetOrDesiredPrice = dto.Budget,
            AskingPrice = dto.AskingPrice,
            Usage = dto.Usage?.Trim(),
            Topic = dto.Topic?.Trim(),
            ConditionDescription = dto.Condition?.Trim(),
            Requirements = dto.Requirements?.Trim(),
            Question = dto.Question?.Trim(),
            Status = ConsultationStatus.PendingExpertReview,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        if (photos.Count > 0)
        {
            foreach (var file in photos)
            {
                var fullPath = await attachmentStorage.SaveAsync(consultation.Id, file);

                consultation.Attachments.Add(
                    new ConsultationAttachment
                    {
                        ConsultationId = consultation.Id,
                        FileName = Path.GetFileName(file.FileName),
                        StoredPath = fullPath,
                        ContentType = file.ContentType,
                        FileSize = file.Length,
                        UploadedAt = DateTime.UtcNow,
                    }
                );
            }
        }

        dbContext.Consultations.Add(consultation);
        await dbContext.SaveChangesAsync();

        var created = await LoadConsultationQuery().FirstAsync(c => c.Id == consultation.Id);
        return ServiceResponse<ConsultationDto>.Success(MapToDto(created));
    }

    /// <summary>
    /// Executes the assign Expert Async operation for consultation Service.
    /// </summary>
    public async Task<ServiceResponse<ConsultationDto>> AssignExpertAsync(
        string customerId,
        AssignExpertDto dto
    )
    {
        var consultation = await LoadConsultationQuery()
            .FirstOrDefaultAsync(c => c.Id == dto.RequestId && c.CustomerId == customerId);

        var notFound = ConsultationValidation.RequireConsultation<ConsultationDto>(
            consultation,
            "Consultation request not found."
        );
        if (notFound is not null)
            return notFound;

        if (consultation!.Status != ConsultationStatus.PendingExpertReview || consultation.ExpertId is not null)
            return ServiceResponse<ConsultationDto>.Failure(ServiceResponseStatusCodes.BadRequest, ServiceResponseMessages.ThisRequestHasAlreadyBeenAssignedOrReviewed);

        var expert = await dbContext
            .ExpertProfiles.Include(e => e.User)
            .Include(e => e.ExpertSpecialties)
                .ThenInclude(es => es.Specialty)
            .FirstOrDefaultAsync(e =>
                e.Id == dto.ExpertId
                && e.ApprovalStatus == ExpertApprovalStatus.Approved
                && e.IsAvailable
            );

        var expertError = ConsultationValidation.RequireExpert(expert);
        if (expertError is not null)
            return expertError;

        consultation.ExpertId = expert!.Id;
        consultation.Expert = expert;
        consultation.AgreedPrice = consultation.Type == ConsultationType.General ? 0m : expert.ConsultationPrice;
        consultation.CustomerPriceApproved = false;
        consultation.Status = ConsultationStatus.PendingExpertReview;
        consultation.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync();

        return ServiceResponse<ConsultationDto>.Success(MapToDto(consultation!));
    }

    /// <summary>
    /// Executes the list My Consultations Async operation for consultation Service.
    /// </summary>
    public async Task<ServiceResponse<List<ConsultationDto>>> ListMyConsultationsAsync(
        string userId,
        bool isAdmin
    )
    {
        var query = LoadConsultationQuery();

        if (!isAdmin)
        {
            query = query.Where(c =>
                c.CustomerId == userId || (c.Expert != null && c.Expert.UserId == userId)
            );
        }

        var items = await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
        return ServiceResponse<List<ConsultationDto>>.Success(items.Select(MapToDto).ToList());
    }

    /// <summary>
    /// Returns consultation Async as part of the consultation Service workflow.
    /// </summary>
    public async Task<ServiceResponse<ConsultationDto>> GetConsultationAsync(
        Guid id,
        string userId,
        bool isAdmin
    )
    {
        var consultation = await LoadConsultationQuery().FirstOrDefaultAsync(c => c.Id == id);
        var notFound = ConsultationValidation.RequireConsultation<ConsultationDto>(consultation);
        if (notFound is not null)
            return notFound;

        if (!IsAuthorizedParticipant(consultation!, userId, isAdmin))
            return ServiceResponse<ConsultationDto>.Failure(ServiceResponseStatusCodes.Forbidden, ServiceResponseMessages.YouDoNotHaveAccessToThisConsultation);

        return ServiceResponse<ConsultationDto>.Success(MapToDto(consultation!));
    }

    public async Task<
        ServiceResponse<(byte[] Bytes, string ContentType, string FileName)>
    > GetAttachmentAsync(Guid consultationId, Guid attachmentId, string userId, bool isAdmin)
    {
        var consultation = await dbContext
            .Consultations.Include(c => c.Expert)
            .Include(c => c.Attachments)
            .FirstOrDefaultAsync(c => c.Id == consultationId);

        if (consultation is null)
            return ServiceResponse<(byte[], string, string)>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ConsultationNotFound
            );

        if (!IsAuthorizedParticipant(consultation, userId, isAdmin))
            return ServiceResponse<(byte[], string, string)>.Failure(
                ServiceResponseStatusCodes.Forbidden,
                ServiceResponseMessages.AccessToAttachmentDenied
            );

        var attachment = consultation.Attachments.FirstOrDefault(a => a.Id == attachmentId);
        if (attachment is null)
            return ServiceResponse<(byte[], string, string)>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.AttachmentNotFound
            );

        var bytes = await attachmentStorage.ReadAsync(attachment.StoredPath);
        if (bytes is null)
            return ServiceResponse<(byte[], string, string)>.Failure(ServiceResponseStatusCodes.NotFound, ServiceResponseMessages.AttachmentFileIsMissing);
        return ServiceResponse<(byte[], string, string)>.Success(
            (bytes, attachment.ContentType, attachment.FileName)
        );
    }

    /// <summary>
    /// Executes the expert Review Async operation for consultation Service.
    /// </summary>
    public async Task<ServiceResponse<ConsultationDto>> ExpertReviewAsync(
        Guid id,
        string expertUserId,
        ExpertReviewDto dto
    )
    {
        var consultation = await LoadConsultationQuery().FirstOrDefaultAsync(c => c.Id == id);
        var notFound = ConsultationValidation.RequireConsultation<ConsultationDto>(consultation);
        if (notFound is not null)
            return notFound;

        var expertError = ConsultationValidation.RequireAssignedExpert(
            consultation!,
            expertUserId,
            "Only the assigned expert can review this request."
        );
        if (expertError is not null)
            return expertError;

        if (consultation!.Status != ConsultationStatus.PendingExpertReview)
            return ServiceResponse<ConsultationDto>.Failure(ServiceResponseStatusCodes.BadRequest, ServiceResponseMessages.ThisRequestIsNotAwaitingExpertReview);

        if (!dto.Accepted)
        {
            consultation.Status = ConsultationStatus.Rejected;
            consultation.UpdatedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();
            return ServiceResponse<ConsultationDto>.Success(MapToDto(consultation));
        }

        if (dto.ProposedPrice.HasValue)
        {
            if (dto.ProposedPrice.Value < 0)
                return ServiceResponse<ConsultationDto>.Failure(
                    ServiceResponseStatusCodes.BadRequest,
                    ServiceResponseMessages.PriceCannotBeNegative
                );
            consultation.AgreedPrice = dto.ProposedPrice.Value;
        }

        consultation.CustomerPriceApproved = false;
        consultation.Status = consultation.AgreedPrice == 0m
            ? ConsultationStatus.InProgress
            : ConsultationStatus.AwaitingCustomerApproval;
        consultation.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync();
        return ServiceResponse<ConsultationDto>.Success(MapToDto(consultation));
    }

    /// <summary>
    /// Executes the customer Approve Price Async operation for consultation Service.
    /// </summary>
    public async Task<ServiceResponse<ConsultationDto>> CustomerApprovePriceAsync(
        Guid id,
        string customerId,
        CustomerPriceApprovalDto dto
    )
    {
        var consultation = await LoadConsultationQuery()
            .FirstOrDefaultAsync(c => c.Id == id && c.CustomerId == customerId);
        if (consultation is null)
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ConsultationNotFound
            );

        if (!dto.Approved)
        {
            consultation.Status = ConsultationStatus.Cancelled;
            consultation.UpdatedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();
            return ServiceResponse<ConsultationDto>.Success(MapToDto(consultation));
        }

        if (consultation.Status is not (ConsultationStatus.AwaitingCustomerApproval or ConsultationStatus.AwaitingPayment))
            return ServiceResponse<ConsultationDto>.Failure(ServiceResponseStatusCodes.BadRequest, ServiceResponseMessages.TheExpertMustAcceptTheRequestBeforePriceApproval);

        consultation.CustomerPriceApproved = true;
        consultation.Status = consultation.AgreedPrice == 0m
            ? ConsultationStatus.InProgress
            : ConsultationStatus.AwaitingPayment;
        consultation.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();

        return ServiceResponse<ConsultationDto>.Success(MapToDto(consultation));
    }

    /// <summary>
    /// Submits recommendation Async as part of the consultation Service workflow.
    /// </summary>
    public async Task<ServiceResponse<ConsultationDto>> SubmitRecommendationAsync(
        Guid id,
        string expertUserId,
        SubmitRecommendationDto dto
    )
    {
        var consultation = await LoadConsultationQuery().FirstOrDefaultAsync(c => c.Id == id);
        var notFound = ConsultationValidation.RequireConsultation<ConsultationDto>(consultation);
        if (notFound is not null)
            return notFound;

        var expertError = ConsultationValidation.RequireAssignedExpert(
            consultation!,
            expertUserId,
            "Only the assigned expert can submit a recommendation."
        );
        if (expertError is not null)
            return expertError;

        if (consultation!.Recommendation is null)
        {
            var recommendation = new ExpertRecommendation
            {
                ConsultationId = consultation.Id,
                ExpertId = consultation.Expert!.Id,
                TextAr = dto.TextAr.Trim(),
                TextEn = string.IsNullOrWhiteSpace(dto.TextEn)
                    ? dto.TextAr.Trim()
                    : dto.TextEn.Trim(),
                InitialEvaluation = dto.InitialEvaluation?.Trim(),
                PriceRange = dto.PriceRange?.Trim(),
                InspectionPoints = dto.InspectionPoints?.Trim(),
            };
            dbContext.ExpertRecommendations.Add(recommendation);
            consultation.Recommendation = recommendation;
        }
        else
        {
            consultation.Recommendation.TextAr = dto.TextAr.Trim();
            consultation.Recommendation.TextEn = string.IsNullOrWhiteSpace(dto.TextEn)
                ? dto.TextAr.Trim()
                : dto.TextEn.Trim();
            consultation.Recommendation.InitialEvaluation = dto.InitialEvaluation?.Trim();
            consultation.Recommendation.PriceRange = dto.PriceRange?.Trim();
            consultation.Recommendation.InspectionPoints = dto.InspectionPoints?.Trim();
        }

        consultation.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();

        return ServiceResponse<ConsultationDto>.Success(MapToDto(consultation));
    }

    /// <summary>
    /// Executes the list Messages Async operation for consultation Service.
    /// </summary>
    public async Task<ServiceResponse<List<MessageDto>>> ListMessagesAsync(
        Guid consultationId,
        string userId,
        bool isAdmin
    )
    {
        var consultation = await dbContext
            .Consultations.Include(c => c.Expert)
            .Include(c => c.Messages)
            .Include(c => c.Payments)
            .FirstOrDefaultAsync(c => c.Id == consultationId);

        if (consultation is null)
            return ServiceResponse<List<MessageDto>>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ConsultationNotFound
            );

        if (!IsAuthorizedParticipant(consultation, userId, isAdmin))
            return ServiceResponse<List<MessageDto>>.Failure(
                ServiceResponseStatusCodes.Forbidden,
                ServiceResponseMessages.AccessToMessagesDenied
            );

        if (!ConsultationChatAccess.CanRead(consultation))
            return ServiceResponse<List<MessageDto>>.Failure(
                ServiceResponseStatusCodes.Forbidden,
                ServiceResponseMessages.PaymentMustBeConfirmedBeforeMessaging
            );

        var customer = await dbContext.Users
            .Where(user => user.Id == consultation.CustomerId)
            .Select(user => new { user.FirstName, user.LastName, user.Email })
            .FirstOrDefaultAsync();
        var customerName = FormatUserDisplayName(
            customer?.FirstName,
            customer?.LastName,
            customer?.Email
        );

        var messages = consultation
            .Messages.OrderBy(m => m.SentAt)
            .Select(message => MapToDto(
                message,
                message.SenderRole.Equals("expert", StringComparison.OrdinalIgnoreCase)
                    ? consultation.Expert?.NameAr ?? string.Empty
                    : customerName,
                message.SenderRole.Equals("expert", StringComparison.OrdinalIgnoreCase)
                    ? consultation.Expert?.NameEn ?? string.Empty
                    : customerName
            ))
            .ToList();

        return ServiceResponse<List<MessageDto>>.Success(messages);
    }

    /// <summary>
    /// Sends message Async as part of the consultation Service workflow.
    /// </summary>
    public async Task<ServiceResponse<MessageDto>> SendMessageAsync(
        Guid consultationId,
        string userId,
        SendMessageDto dto
    )
    {
        var consultation = await dbContext
            .Consultations.Include(c => c.Expert)
            .Include(c => c.Payments)
            .FirstOrDefaultAsync(c => c.Id == consultationId);

        var validationError = ConsultationValidation.ValidateSendMessage(
            consultation,
            userId,
            out var isCustomer
        );
        if (validationError is not null)
            return validationError;

        var message = new Message
        {
            ConsultationId = consultation!.Id,
            SenderId = userId,
            SenderRole = isCustomer ? "customer" : "expert",
            Text = dto.Text.Trim(),
            SentAt = DateTime.UtcNow,
        };

        dbContext.Messages.Add(message);
        consultation.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();

        var sender = await dbContext.Users
            .Where(user => user.Id == userId)
            .Select(user => new { user.FirstName, user.LastName, user.Email })
            .FirstOrDefaultAsync();
        var userDisplayName = FormatUserDisplayName(
            sender?.FirstName,
            sender?.LastName,
            sender?.Email
        );
        var senderNameAr = isCustomer
            ? userDisplayName
            : consultation.Expert?.NameAr ?? userDisplayName;
        var senderNameEn = isCustomer
            ? userDisplayName
            : consultation.Expert?.NameEn ?? userDisplayName;

        return ServiceResponse<MessageDto>.Success(
            MapToDto(message, senderNameAr, senderNameEn)
        );
    }

    /// <summary>
    /// Executes the complete Consultation Async operation for consultation Service.
    /// </summary>
    public async Task<ServiceResponse<ConsultationDto>> CompleteConsultationAsync(
        Guid id,
        string userId,
        bool isAdmin
    )
    {
        var consultation = await LoadConsultationQuery().FirstOrDefaultAsync(c => c.Id == id);
        if (consultation is null)
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ConsultationNotFound
            );

        if (!IsAuthorizedParticipant(consultation, userId, isAdmin))
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.Forbidden,
                ServiceResponseMessages.NotAuthorizedToCompleteThisConsultation
            );

        if (consultation.Status != ConsultationStatus.InProgress)
            return ServiceResponse<ConsultationDto>.Failure(ServiceResponseStatusCodes.BadRequest, ServiceResponseMessages.OnlyInProgressConsultationsCanBeCompleted);

        consultation.Status = ConsultationStatus.Completed;
        consultation.UpdatedAt = DateTime.UtcNow;
        if (consultation.Expert is not null)
        {
            consultation.Expert.ConsultationCount += 1;
        }

        await dbContext.SaveChangesAsync();

        return ServiceResponse<ConsultationDto>.Success(MapToDto(consultation));
    }

    /// <summary>
    /// Cancels consultation Async as part of the consultation Service workflow.
    /// </summary>
    public async Task<ServiceResponse<ConsultationDto>> CancelConsultationAsync(
        Guid id,
        string userId,
        bool isAdmin
    )
    {
        var consultation = await LoadConsultationQuery().FirstOrDefaultAsync(c => c.Id == id);
        if (consultation is null)
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ConsultationNotFound
            );

        if (!IsAuthorizedParticipant(consultation, userId, isAdmin))
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.Forbidden,
                ServiceResponseMessages.NotAuthorizedToCancelThisConsultation
            );

        if (consultation.Status is ConsultationStatus.Completed or ConsultationStatus.Cancelled or ConsultationStatus.Rejected)
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.ThisConsultationCanNoLongerBeCancelled
            );

        if (
            consultation.Status is ConsultationStatus.InProgress or ConsultationStatus.ReadyToStart
            || consultation.Payments.Any(payment => payment.Status == PaymentStatus.Succeeded)
        )
            return ServiceResponse<ConsultationDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                "An active or paid consultation cannot be cancelled through this endpoint."
            );

        consultation.Status = ConsultationStatus.Cancelled;
        consultation.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();

        return ServiceResponse<ConsultationDto>.Success(MapToDto(consultation));
    }

    /// <summary>
    /// Submits rating Async as part of the consultation Service workflow.
    /// </summary>
    public async Task<ServiceResponse<RatingDto>> SubmitRatingAsync(
        Guid id,
        string customerId,
        SubmitRatingDto dto
    )
    {
        var consultation = await LoadConsultationQuery()
            .FirstOrDefaultAsync(c => c.Id == id && c.CustomerId == customerId);
        var ratingError = ConsultationValidation.ValidateRating(consultation);
        if (ratingError is not null)
            return ratingError;

        var review = new Review
        {
            ConsultationId = consultation!.Id,
            CustomerId = customerId,
            ExpertId = consultation.ExpertId!.Value,
            Score = dto.Score,
            Comment = dto.Comment?.Trim(),
            CreatedAt = DateTime.UtcNow,
        };

        dbContext.Reviews.Add(review);
        await dbContext.SaveChangesAsync();

        var avgRating = await dbContext
            .Reviews.Where(r => r.ExpertId == consultation.ExpertId.Value && !r.IsHidden)
            .AverageAsync(r => (double)r.Score);

        var expert = await dbContext.ExpertProfiles.FirstAsync(e =>
            e.Id == consultation.ExpertId.Value
        );
        expert.Rating = Math.Round(avgRating, 2);
        await dbContext.SaveChangesAsync();

        return ServiceResponse<RatingDto>.Success(
            new RatingDto
            {
                Score = review.Score,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt,
            }
        );
    }

    /// <summary>
    /// Executes the can Access Async operation for consultation Service.
    /// </summary>
    public async Task<bool> CanAccessAsync(string userId, string consultationId)
    {
        if (!Guid.TryParse(consultationId, out var id)) return false;
        var consultation = await dbContext.Consultations
            .Include(c => c.Expert)
            .Include(c => c.Payments)
            .FirstOrDefaultAsync(c => c.Id == id);
        return consultation is not null
            && IsAuthorizedParticipant(consultation, userId, false)
            && ConsultationChatAccess.CanRead(consultation);
    }

    /// <summary>
    /// Executes the load Consultation Query operation for consultation Service.
    /// </summary>
    private IQueryable<Consultation> LoadConsultationQuery() =>
        dbContext
            .Consultations.Include(c => c.Expert)
                .ThenInclude(e => e!.User)
            .Include(c => c.Expert)
                .ThenInclude(e => e!.ExpertSpecialties)
                    .ThenInclude(es => es.Specialty)
            .Include(c => c.Attachments)
            .Include(c => c.Recommendation)
            .Include(c => c.Payments)
            .Include(c => c.Review);

    /// <summary>
    /// Executes the is Authorized Participant operation for consultation Service.
    /// </summary>
    private static bool IsAuthorizedParticipant(Consultation c, string userId, bool isAdmin) =>
        isAdmin || c.CustomerId == userId || (c.Expert != null && c.Expert.UserId == userId);

    /// <summary>
    /// Maps to Dto as part of the consultation Service workflow.
    /// </summary>
    private static MessageDto MapToDto(
        Message message,
        string senderNameAr,
        string senderNameEn
    ) => new()
    {
        Id = message.Id,
        ConsultationId = message.ConsultationId,
        SenderRole = message.SenderRole,
        SenderNameAr = senderNameAr,
        SenderNameEn = senderNameEn,
        Text = message.Text,
        SentAt = message.SentAt,
    };

    private static string FormatUserDisplayName(
        string? firstName,
        string? lastName,
        string? email
    )
    {
        var fullName = $"{firstName} {lastName}".Trim();
        return string.IsNullOrWhiteSpace(fullName) ? email ?? string.Empty : fullName;
    }

    /// <summary>
    /// Maps to Dto as part of the consultation Service workflow.
    /// </summary>
    private static ConsultationDto MapToDto(Consultation c)
    {
        var latestPayment = c.Payments.OrderByDescending(p => p.CreatedAt).FirstOrDefault();

        return new ConsultationDto
        {
            Id = c.Id,
            Title = c.Model ?? c.Question ?? c.Type.ToString(),
            Status = c.Status.ToString(),
            AgreedPrice = new MoneyDto { Amount = c.AgreedPrice, Currency = c.Currency },
            CustomerPriceApproved = c.CustomerPriceApproved,
            PaymentStatus = latestPayment?.Status.ToString(),
            CreatedAt = c.CreatedAt,
            Request = new ConsultationRequestDetailsDto
            {
                Type = c.Type.ToString().ToLowerInvariant(),
                Model = c.Model,
                DesiredPrice = c.BudgetOrDesiredPrice.HasValue
                    ? new MoneyDto { Amount = c.BudgetOrDesiredPrice.Value, Currency = c.Currency }
                    : null,
                Condition = c.ConditionDescription,
                Requirements = c.Requirements,
                Question = c.Question,
                Photos = c
                    .Attachments.Select(a => new AttachmentDto
                    {
                        Id = a.Id,
                        FileName = a.FileName,
                        ContentType = a.ContentType,
                        FileSize = a.FileSize,
                        Url = $"/api/v1/consultations/{c.Id}/attachments/{a.Id}",
                    })
                    .ToList(),
            },
            Expert = c.Expert is null ? null : ExpertService.MapToDto(c.Expert),
            Recommendation = c.Recommendation is null
                ? null
                : new RecommendationDto
                {
                    Text = new LocalizedTextDto
                    {
                        Ar = c.Recommendation.TextAr,
                        En = c.Recommendation.TextEn,
                    },
                    InitialEvaluation = c.Recommendation.InitialEvaluation,
                    PriceRange = c.Recommendation.PriceRange,
                    InspectionPoints = c.Recommendation.InspectionPoints,
                    CreatedAt = c.Recommendation.CreatedAt,
                },
            Rating = c.Review is null
                ? null
                : new RatingDto
                {
                    Score = c.Review.Score,
                    Comment = c.Review.Comment,
                    CreatedAt = c.Review.CreatedAt,
                },
        };
    }
}
