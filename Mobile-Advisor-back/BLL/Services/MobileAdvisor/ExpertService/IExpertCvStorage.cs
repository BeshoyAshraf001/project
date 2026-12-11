using Microsoft.AspNetCore.Http;

namespace BLL.Services.MobileAdvisor;

/// <summary>
/// Persists and retrieves uploaded expert CV files from the configured storage backend.
/// </summary>
public interface IExpertCvStorage
{
    Task<string> SaveAsync(int expertId, IFormFile file, CancellationToken cancellationToken = default);
    Task<byte[]?> ReadAsync(string storedPath, CancellationToken cancellationToken = default);
    Task DeleteAsync(string storedPath, CancellationToken cancellationToken = default);
}
