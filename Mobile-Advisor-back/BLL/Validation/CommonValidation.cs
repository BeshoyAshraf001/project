using BLL.Common;
using Microsoft.AspNetCore.Http;

namespace BLL.Validation;

/// <summary>
/// Shared validation helpers for common field checks across BLL services.
/// </summary>
public static class CommonValidation
{
    public static ServiceResponse<T>? RequireNotBlank<T>(string? value, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
            return ServiceResponse<T>.Failure(ServiceResponseStatusCodes.BadRequest, message);

        return null;
    }

    public static ServiceResponse<T>? RequireNonNegative<T>(decimal value, string message)
    {
        if (value < 0)
            return ServiceResponse<T>.Failure(ServiceResponseStatusCodes.BadRequest, message);

        return null;
    }
}
