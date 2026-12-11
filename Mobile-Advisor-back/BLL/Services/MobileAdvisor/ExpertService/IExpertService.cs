using BLL.Common;
using BLL.DTOs.MobileAdvisor;
using Microsoft.AspNetCore.Http;

namespace BLL.Services.MobileAdvisor;

/// <summary>
/// Defines or implements the application operations for iExpert Service, coordinating validation, business rules, and data access.
/// </summary>
public interface IExpertService
{
    Task<ServiceResponse<List<ExpertDto>>> ListApprovedExpertsAsync(
        string? type = null,
        double? minRating = null
    );
    Task<ServiceResponse<ExpertDto>> GetExpertByIdAsync(int id);
    Task<ServiceResponse<ExpertDto>> GetMyProfileAsync(string userId);
    Task<ServiceResponse<ExpertDto>> UpdateMyProfileAsync(
        string userId,
        UpdateExpertProfileDto dto
    );
    Task<ServiceResponse<ExpertCvMetadataDto>> UploadMyCvAsync(string userId, IFormFile file);
    Task<ServiceResponse<(byte[] Bytes, string ContentType, string FileName)>> GetMyCvAsync(
        string userId
    );
}
