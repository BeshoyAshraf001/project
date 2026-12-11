using BLL.Common;
using BLL.DTOs.MobileAdvisor;

namespace BLL.Services.MobileAdvisor;

/// <summary>
/// Defines or implements the application operations for iAdmin Service, coordinating validation, business rules, and data access.
/// </summary>
public interface IAdminService
{
    Task<ServiceResponse<List<AdminExpertApplicationDto>>> ListExpertApplicationsAsync(
        string? status = null
    );
    Task<ServiceResponse<List<AdminExpertApplicationDto>>> GetPendingExpertsAsync();
    Task<ServiceResponse<AdminExpertApplicationDto>> GetExpertApplicationByIdAsync(int expertId);
    Task<ServiceResponse<(byte[] Bytes, string ContentType, string FileName)>> GetExpertCvAsync(
        int expertId
    );
    Task<ServiceResponse<AdminExpertApplicationDto>> SetExpertApprovalAsync(
        int expertId,
        ExpertApprovalDto dto,
        string? adminUserId = null
    );
    Task<ServiceResponse> SetUserActiveStatusAsync(string userId, bool isActive);
    Task<ServiceResponse<List<SpecialtyDto>>> ListSpecialtiesAsync();
    Task<ServiceResponse<SpecialtyDto>> CreateSpecialtyAsync(UpsertSpecialtyDto dto);
    Task<ServiceResponse<List<ReportDto>>> ListReportsAsync();
    Task<ServiceResponse<ReportDto>> CreateReportAsync(string reporterId, CreateReportDto dto);
    Task<ServiceResponse<ReportDto>> HandleReportAsync(Guid reportId, ReportActionDto dto);
    Task<ServiceResponse> ModerateReviewAsync(Guid reviewId, ReviewModerationDto dto);
}
