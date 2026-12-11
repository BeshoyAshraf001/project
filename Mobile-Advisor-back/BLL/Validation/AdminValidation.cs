using BLL.Common;
using BLL.DTOs.MobileAdvisor;
using DAL.Data;
using DAL.Enums.Experts;
using DAL.Enums.Reports;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace BLL.Validation;

/// <summary>
/// Validation helpers for admin operations.
/// </summary>
public static class AdminValidation
{
    /// <summary>
    /// Validates new Specialty Code Async as part of the admin Validation workflow.
    /// </summary>
    public static async Task<ServiceResponse<SpecialtyDto>?> ValidateNewSpecialtyCodeAsync(
        AppDbContext dbContext,
        string code
    )
    {
        if (await dbContext.Specialties.AnyAsync(s => s.Code == code))
            return ServiceResponse<SpecialtyDto>.Failure(
                ServiceResponseStatusCodes.Conflict,
                ServiceResponseMessages.SpecialtyCodeAlreadyExists
            );

        return null;
    }

    /// <summary>
    /// Validates report Status as part of the admin Validation workflow.
    /// </summary>
    public static ServiceResponse<ReportDto>? ValidateReportStatus(
        string? rawStatus,
        out ReportStatus status
    )
    {
        if (
            string.IsNullOrWhiteSpace(rawStatus)
            || !Enum.TryParse(rawStatus.Trim(), ignoreCase: true, out status)
            || !Enum.IsDefined(status)
        )
        {
            status = default;
            return ServiceResponse<ReportDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.InvalidReportStatus
            );
        }

        return null;
    }

    /// <summary>
    /// Parses an optional expert approval status filter ("Pending", "Approved", "Rejected", or "All").
    /// </summary>
    public static ServiceResponse<List<AdminExpertApplicationDto>>? ValidateExpertApprovalStatus(
        string? rawStatus,
        out ExpertApprovalStatus? status
    )
    {
        if (
            string.IsNullOrWhiteSpace(rawStatus)
            || rawStatus.Trim().Equals("all", StringComparison.OrdinalIgnoreCase)
        )
        {
            status = null;
            return null;
        }

        if (
            !Enum.TryParse<ExpertApprovalStatus>(rawStatus.Trim(), ignoreCase: true, out var parsed)
            || !Enum.IsDefined(parsed)
        )
        {
            status = null;
            return ServiceResponse<List<AdminExpertApplicationDto>>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.InvalidExpertApprovalStatus
            );
        }

        status = parsed;
        return null;
    }

    /// <summary>
    /// Validates the admin expert approval/rejection payload.
    /// </summary>
    public static ServiceResponse<AdminExpertApplicationDto>? ValidateExpertApprovalRequest(
        ExpertApprovalDto dto
    )
    {
        if (!dto.Approved && dto.RejectionReason?.Trim().Length > 1000)
            return ServiceResponse<AdminExpertApplicationDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.RejectionReasonCannotExceed1000Characters
            );

        return null;
    }
}
