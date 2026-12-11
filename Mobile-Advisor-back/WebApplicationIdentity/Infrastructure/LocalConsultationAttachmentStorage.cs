using BLL.Services.MobileAdvisor.ConsultationService;
using Microsoft.AspNetCore.Http;

namespace WebApplicationIdentity.Infrastructure;

/// <summary>
/// Defines the local Consultation Attachment Storage component and its responsibility within the backend application.
/// </summary>
public sealed class LocalConsultationAttachmentStorage(IWebHostEnvironment environment)
    : IConsultationAttachmentStorage
{
    /// <summary>
    /// Executes the save Async operation for local Consultation Attachment Storage.
    /// </summary>
    public async Task<string> SaveAsync(
        Guid consultationId,
        IFormFile file,
        CancellationToken cancellationToken = default
    )
    {
        var directory = Path.Combine(environment.ContentRootPath, "App_Data", "ConsultationAttachments", consultationId.ToString("N"));
        Directory.CreateDirectory(directory);
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var path = Path.Combine(directory, $"{Guid.NewGuid():N}{extension}");
        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(stream, cancellationToken);
        return path;
    }

    /// <summary>
    /// Executes the read Async operation for local Consultation Attachment Storage.
    /// </summary>
    public async Task<byte[]?> ReadAsync(string storedPath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(storedPath)) return null;
        return await File.ReadAllBytesAsync(storedPath, cancellationToken);
    }
}
