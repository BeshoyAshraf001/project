using BLL.Services.MobileAdvisor;
using Microsoft.AspNetCore.Http;

namespace WebApplicationIdentity.Infrastructure;

/// <summary>
/// Stores and reads uploaded expert CV documents under the local App_Data directory.
/// </summary>
public sealed class LocalExpertCvStorage(IWebHostEnvironment environment) : IExpertCvStorage
{
    /// <summary>
    /// Saves the uploaded CV file for the specified expert and returns the stored file path.
    /// </summary>
    public async Task<string> SaveAsync(
        int expertId,
        IFormFile file,
        CancellationToken cancellationToken = default
    )
    {
        var directory = Path.Combine(
            environment.ContentRootPath,
            "App_Data",
            "ExpertCvs",
            expertId.ToString()
        );
        Directory.CreateDirectory(directory);
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var path = Path.Combine(directory, $"{Guid.NewGuid():N}{extension}");
        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(stream, cancellationToken);
        return path;
    }

    /// <summary>
    /// Reads the stored CV bytes from disk, or returns null if the file no longer exists.
    /// </summary>
    public async Task<byte[]?> ReadAsync(string storedPath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(storedPath)) return null;
        return await File.ReadAllBytesAsync(storedPath, cancellationToken);
    }

    /// <summary>
    /// Deletes a previously stored CV file if it exists.
    /// </summary>
    public Task DeleteAsync(string storedPath, CancellationToken cancellationToken = default)
    {
        if (File.Exists(storedPath))
        {
            File.Delete(storedPath);
        }

        return Task.CompletedTask;
    }
}
