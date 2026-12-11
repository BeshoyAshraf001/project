using Microsoft.AspNetCore.Http;

namespace BLL.Common;

/// <summary>
/// Standardized response record for service operations without a return payload.
/// </summary>
public record ServiceResponse(bool IsSuccess, int StatusCode, string? ErrorMessage = null)
{
    /// <summary>
    /// Executes the success operation for service Response.
    /// </summary>
    public static ServiceResponse Success(int statusCode = StatusCodes.Status200OK) =>
        new(true, statusCode);

    /// <summary>
    /// Executes the failure operation for service Response.
    /// </summary>
    public static ServiceResponse Failure(int statusCode, string errorMessage) =>
        new(false, statusCode, errorMessage);
}

/// <summary>
/// Standardized response record for service operations returning a typed payload.
/// </summary>
public record ServiceResponse<T>(bool IsSuccess, int StatusCode, string? ErrorMessage = null, T? Data = default)
    : ServiceResponse(IsSuccess, StatusCode, ErrorMessage)
{
    /// <summary>
    /// Executes the success operation for service Response.
    /// </summary>
    public static ServiceResponse<T> Success(T data, int statusCode = StatusCodes.Status200OK) =>
        new(true, statusCode, null, data);

    /// <summary>
    /// Executes the failure operation for service Response.
    /// </summary>
    public static new ServiceResponse<T> Failure(int statusCode, string errorMessage) =>
        new(false, statusCode, errorMessage, default);
}
