using BLL.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace BLL.Validation;

/// <summary>
/// Validation helpers for ASP.NET Core Identity operations.
/// </summary>
public static class IdentityValidation
{
    /// <summary>
    /// Checks result as part of the identity Validation workflow.
    /// </summary>
    public static ServiceResponse? CheckResult(IdentityResult result)
    {
        if (result.Succeeded)
            return null;

        var errors = string.Join("; ", result.Errors.Select(e => e.Description));
        return ServiceResponse.Failure(ServiceResponseStatusCodes.BadRequest, errors);
    }

    public static ServiceResponse<T>? CheckResult<T>(IdentityResult result)
    {
        if (result.Succeeded)
            return null;

        var errors = string.Join("; ", result.Errors.Select(e => e.Description));
        return ServiceResponse<T>.Failure(ServiceResponseStatusCodes.BadRequest, errors);
    }
}
