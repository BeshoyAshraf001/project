using BLL.Common;
using BLL.DTOs.MobileAdvisor;

namespace BLL.Services.MobileAdvisor;

/// <summary>
/// Defines or implements the application operations for iConsultation Service, coordinating validation, business rules, and data access.
/// </summary>
public interface IConsultationService
{
    Task<ServiceResponse<ConsultationDto>> CreateRequestAsync(
        string customerId,
        CreateConsultationRequestDto dto
    );
    Task<ServiceResponse<ConsultationDto>> AssignExpertAsync(
        string customerId,
        AssignExpertDto dto
    );
    Task<ServiceResponse<List<ConsultationDto>>> ListMyConsultationsAsync(
        string userId,
        bool isAdmin
    );
    Task<ServiceResponse<ConsultationDto>> GetConsultationAsync(
        Guid id,
        string userId,
        bool isAdmin
    );
    Task<ServiceResponse<(byte[] Bytes, string ContentType, string FileName)>> GetAttachmentAsync(
        Guid consultationId,
        Guid attachmentId,
        string userId,
        bool isAdmin
    );
    Task<ServiceResponse<ConsultationDto>> ExpertReviewAsync(
        Guid id,
        string expertUserId,
        ExpertReviewDto dto
    );
    Task<ServiceResponse<ConsultationDto>> CustomerApprovePriceAsync(
        Guid id,
        string customerId,
        CustomerPriceApprovalDto dto
    );
    Task<ServiceResponse<ConsultationDto>> SubmitRecommendationAsync(
        Guid id,
        string expertUserId,
        SubmitRecommendationDto dto
    );
    Task<ServiceResponse<List<MessageDto>>> ListMessagesAsync(
        Guid consultationId,
        string userId,
        bool isAdmin
    );
    Task<ServiceResponse<MessageDto>> SendMessageAsync(
        Guid consultationId,
        string userId,
        SendMessageDto dto
    );
    Task<ServiceResponse<ConsultationDto>> CompleteConsultationAsync(
        Guid id,
        string userId,
        bool isAdmin
    );
    Task<ServiceResponse<ConsultationDto>> CancelConsultationAsync(
        Guid id,
        string userId,
        bool isAdmin
    );
    Task<ServiceResponse<RatingDto>> SubmitRatingAsync(
        Guid id,
        string customerId,
        SubmitRatingDto dto
    );
    Task<bool> CanAccessAsync(string userId, string consultationId);
}
