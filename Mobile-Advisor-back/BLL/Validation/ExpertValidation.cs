using BLL.Common;
using Microsoft.AspNetCore.Http;

namespace BLL.Validation;

/// <summary>
/// Validation helpers for expert profile and CV operations.
/// </summary>
public static class ExpertValidation
{
    /// <summary>
    /// Validates an uploaded expert CV file against allowed MIME types, extensions, and size limits.
    /// </summary>
    public static ServiceResponse<T>? ValidateCvFile<T>(
        IFormFile? file,
        IReadOnlySet<string> allowedContentTypes,
        IReadOnlySet<string> allowedExtensions,
        long maxFileSizeBytes
    )
    {
        if (file is null || file.Length == 0)
            return ServiceResponse<T>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.CvFileIsRequired
            );

        var ext = Path.GetExtension(file.FileName);
        if (!allowedContentTypes.Contains(file.ContentType) || !allowedExtensions.Contains(ext))
            return ServiceResponse<T>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.OnlyPdfDocAndDocxCvsAreAllowed
            );

        if (file.Length > maxFileSizeBytes)
            return ServiceResponse<T>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.CvMustBe10MBOrLess
            );

        return null;
    }
}
