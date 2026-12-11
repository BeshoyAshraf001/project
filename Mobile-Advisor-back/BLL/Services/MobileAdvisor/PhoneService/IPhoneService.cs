using BLL.Common;
using BLL.DTOs.MobileAdvisor;

namespace BLL.Services.MobileAdvisor;

/// <summary>
/// Defines or implements the application operations for iPhone Service, coordinating validation, business rules, and data access.
/// </summary>
public interface IPhoneService
{
    Task<ServiceResponse<List<PhoneDto>>> ListActivePhonesAsync(decimal? maxBudget = null, string? brand = null, bool? isNew = null);
    Task<ServiceResponse<List<PhoneDto>>> RecommendPhonesAsync(decimal budget, IReadOnlyCollection<string>? needs = null);
    Task<ServiceResponse<List<PhoneDto>>> ComparePhonesAsync(ComparePhonesDto dto);
    Task<ServiceResponse<PhoneDto>> CreatePhoneAsync(UpsertPhoneDto dto);
    Task<ServiceResponse<PhoneDto>> UpdatePhoneAsync(int id, UpsertPhoneDto dto);
    Task<ServiceResponse> ArchivePhoneAsync(int id);
}
