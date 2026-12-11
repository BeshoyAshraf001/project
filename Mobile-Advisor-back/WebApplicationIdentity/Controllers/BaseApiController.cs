using System.Security.Claims;
using BLL.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace WebApplicationIdentity.Controllers;

/// <summary>
/// Base API Controller providing common response-mapping methods.
/// </summary>
/// <summary>
/// Exposes HTTP endpoints for base Api operations and delegates business work to application services.
/// </summary>
[ApiController]
public abstract class BaseApiController : ControllerBase, Microsoft.AspNetCore.Mvc.Filters.IActionFilter
{
    /// <summary>
    /// Executes the on Action Executing operation for base Api Controller.
    /// </summary>
    [NonAction]
    public void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            var message = string.Join(" ", context.ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Invalid request value." : error.ErrorMessage)
                .Distinct());
            context.Result = BadRequest(new { status = StatusCodes.Status400BadRequest, message });
            return;
        }

    }
    /// <summary>
    /// Executes the on Action Executed operation for base Api Controller.
    /// </summary>
    [NonAction]
    public void OnActionExecuted(Microsoft.AspNetCore.Mvc.Filters.ActionExecutedContext context) { }

    /// <summary>
    /// Attempts to read the authenticated user's ID from the NameIdentifier claim.
    /// </summary>
    protected bool TryGetUserId(out string userId)
    {
        userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        return !string.IsNullOrEmpty(userId);
    }
    /// <summary>
    /// Maps a service operation response into an appropriate IActionResult.
    /// </summary>
    protected IActionResult HandleResult(ServiceResponse result)
    {
        return result.IsSuccess
            ? Ok()
            : StatusCode(
                result.StatusCode,
                new { status = result.StatusCode, message = result.ErrorMessage }
            );
    }

    /// <summary>
    /// Maps a generic service operation response into an appropriate IActionResult.
    /// </summary>
    protected IActionResult HandleResult<T>(ServiceResponse<T> result)
    {
        return result.IsSuccess
            ? Ok(result.Data)
            : StatusCode(
                result.StatusCode,
                new { status = result.StatusCode, message = result.ErrorMessage }
            );
    }

    protected IActionResult HandleCollection<T>(ServiceResponse<List<T>> result) =>
        result.IsSuccess
            ? Ok(new { items = result.Data })
            : StatusCode(result.StatusCode, new { status = result.StatusCode, message = result.ErrorMessage });

    /// <summary>
    /// Maps a binary file service response into a downloadable or inline file response.
    /// </summary>
    protected IActionResult HandleFileResult(
        ServiceResponse<(byte[] Bytes, string ContentType, string FileName)> result,
        bool download = true
    )
    {
        if (!result.IsSuccess)
            return StatusCode(
                result.StatusCode,
                new { status = result.StatusCode, message = result.ErrorMessage }
            );

        if (download)
            return File(result.Data.Bytes, result.Data.ContentType, result.Data.FileName);

        var contentDisposition = new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue("inline");
        contentDisposition.SetHttpFileName(result.Data.FileName);
        Response.Headers.ContentDisposition = contentDisposition.ToString();
        return File(result.Data.Bytes, result.Data.ContentType);
    }
}
