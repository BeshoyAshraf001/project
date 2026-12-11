using Microsoft.AspNetCore.Http;

namespace BLL.Services.MobileAdvisor.ConsultationService;

/// <summary>
/// Defines or implements the application operations for iConsultation Attachment Storage, coordinating validation, business rules, and data access.
/// </summary>
public interface IConsultationAttachmentStorage
{
    Task<string> SaveAsync(Guid consultationId, IFormFile file, CancellationToken cancellationToken = default);
    Task<byte[]?> ReadAsync(string storedPath, CancellationToken cancellationToken = default);
}
