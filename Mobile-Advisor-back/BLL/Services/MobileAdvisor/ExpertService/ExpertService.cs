using BLL.Common;
using BLL.DTOs.MobileAdvisor;
using BLL.Validation;
using DAL.Data;
using DAL.Entities;
using DAL.Enums.Experts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace BLL.Services.MobileAdvisor;

/// <summary>
/// Defines or implements the application operations for expert Service, coordinating validation, business rules, and data access.
/// </summary>
public class ExpertService(AppDbContext dbContext, IExpertCvStorage cvStorage) : IExpertService
{
    private static readonly HashSet<string> AllowedCvContentTypes = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        "application/pdf",
        "application/msword",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
    };

    private static readonly HashSet<string> AllowedCvExtensions = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ".pdf",
        ".doc",
        ".docx",
    };

    private const long MaxCvFileSizeBytes = 10 * 1024 * 1024;
    /// <summary>
    /// Executes the list Approved Experts Async operation for expert Service.
    /// </summary>
    public async Task<ServiceResponse<List<ExpertDto>>> ListApprovedExpertsAsync(
        string? type = null,
        double? minRating = null
    )
    {
        var query = dbContext
            .ExpertProfiles.Include(e => e.User)
            .Include(e => e.ExpertSpecialties)
                .ThenInclude(es => es.Specialty)
            .Where(e =>
                e.ApprovalStatus == ExpertApprovalStatus.Approved
                && e.IsAvailable
                && e.User.IsActive
            );

        if (
            !string.IsNullOrWhiteSpace(type)
            && !type.Equals("all", StringComparison.OrdinalIgnoreCase)
        )
        {
            var normalized = type.Trim().ToLowerInvariant();
            query = query.Where(e =>
                e.ExpertSpecialties.Any(es => es.Specialty.Code == normalized)
            );
        }

        if (minRating.HasValue)
        {
            query = query.Where(e => e.Rating >= minRating.Value);
        }

        var experts = await query
            .OrderByDescending(e => e.Rating)
            .ThenByDescending(e => e.ConsultationCount)
            .ToListAsync();

        return ServiceResponse<List<ExpertDto>>.Success(experts.Select(MapToDto).ToList());
    }

    /// <summary>
    /// Returns expert By Id Async as part of the expert Service workflow.
    /// </summary>
    public async Task<ServiceResponse<ExpertDto>> GetExpertByIdAsync(int id)
    {
        var expert = await dbContext
            .ExpertProfiles.Include(e => e.User)
            .Include(e => e.ExpertSpecialties)
                .ThenInclude(es => es.Specialty)
            .FirstOrDefaultAsync(e =>
                e.Id == id && e.ApprovalStatus == ExpertApprovalStatus.Approved
            );

        if (expert is null)
            return ServiceResponse<ExpertDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ExpertNotFound
            );

        return ServiceResponse<ExpertDto>.Success(MapToDto(expert));
    }

    /// <summary>
    /// Returns my Profile Async as part of the expert Service workflow.
    /// </summary>
    public async Task<ServiceResponse<ExpertDto>> GetMyProfileAsync(string userId)
    {
        var expert = await dbContext
            .ExpertProfiles.Include(e => e.User)
            .Include(e => e.ExpertSpecialties)
                .ThenInclude(es => es.Specialty)
            .FirstOrDefaultAsync(e => e.UserId == userId);

        if (expert is null)
            return ServiceResponse<ExpertDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ExpertProfileNotFound
            );

        return ServiceResponse<ExpertDto>.Success(MapToDto(expert));
    }

    /// <summary>
    /// Updates my Profile Async as part of the expert Service workflow.
    /// </summary>
    public async Task<ServiceResponse<ExpertDto>> UpdateMyProfileAsync(
        string userId,
        UpdateExpertProfileDto dto
    )
    {
        var priceError = CommonValidation.RequireNonNegative<ExpertDto>(
            dto.ConsultationPrice,
            "Consultation price cannot be negative."
        );
        if (priceError is not null)
            return priceError;

        var expert = await dbContext
            .ExpertProfiles.Include(e => e.User)
            .Include(e => e.ExpertSpecialties)
                .ThenInclude(es => es.Specialty)
            .FirstOrDefaultAsync(e => e.UserId == userId);

        if (expert is null)
            return ServiceResponse<ExpertDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ExpertProfileNotFound
            );

        if (!string.IsNullOrWhiteSpace(dto.NameAr))
            expert.NameAr = dto.NameAr.Trim();
        if (!string.IsNullOrWhiteSpace(dto.NameEn))
            expert.NameEn = dto.NameEn.Trim();
        expert.Bio = dto.Bio.Trim();
        expert.ExperienceYears = dto.ExperienceYears;
        expert.ConsultationPrice = dto.ConsultationPrice;
        expert.IsAvailable = dto.IsAvailable;
        expert.IsOnline = dto.IsOnline;

        if (dto.SpecialtyCodes.Count > 0)
        {
            var normalizedCodes = dto
                .SpecialtyCodes.Select(c => c.Trim().ToLowerInvariant())
                .Distinct()
                .ToList();
            var matchedSpecialties = await dbContext
                .Specialties.Where(s => normalizedCodes.Contains(s.Code))
                .ToListAsync();

            expert.ExpertSpecialties.Clear();
            foreach (var spec in matchedSpecialties)
            {
                expert.ExpertSpecialties.Add(
                    new ExpertSpecialty { ExpertProfileId = expert.Id, SpecialtyId = spec.Id }
                );
            }
        }

        await dbContext.SaveChangesAsync();
        return ServiceResponse<ExpertDto>.Success(MapToDto(expert));
    }

    /// <summary>
    /// Uploads or replaces the authenticated expert's CV document.
    /// </summary>
    public async Task<ServiceResponse<ExpertCvMetadataDto>> UploadMyCvAsync(
        string userId,
        IFormFile file
    )
    {
        var fileError = ExpertValidation.ValidateCvFile<ExpertCvMetadataDto>(
            file,
            AllowedCvContentTypes,
            AllowedCvExtensions,
            MaxCvFileSizeBytes
        );
        if (fileError is not null)
            return fileError;

        var expert = await dbContext.ExpertProfiles.FirstOrDefaultAsync(e => e.UserId == userId);
        if (expert is null)
            return ServiceResponse<ExpertCvMetadataDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.ExpertProfileNotFound
            );

        var previousPath = expert.CvStoragePath;
        var storedPath = await cvStorage.SaveAsync(expert.Id, file);
        var uploadedAt = DateTime.UtcNow;

        expert.CvFileName = Path.GetFileName(file.FileName);
        expert.CvContentType = file.ContentType;
        expert.CvSizeBytes = file.Length;
        expert.CvStoragePath = storedPath;
        expert.CvUploadedAt = uploadedAt;

        if (expert.ApprovalStatus == ExpertApprovalStatus.Rejected)
        {
            expert.ApprovalStatus = ExpertApprovalStatus.Pending;
            expert.RejectionReason = null;
            expert.ReviewedAt = null;
            expert.ReviewedByAdminId = null;
        }

        await dbContext.SaveChangesAsync();

        if (!string.IsNullOrWhiteSpace(previousPath) && previousPath != storedPath)
        {
            await cvStorage.DeleteAsync(previousPath);
        }

        return ServiceResponse<ExpertCvMetadataDto>.Success(
            new ExpertCvMetadataDto
            {
                FileName = expert.CvFileName,
                ContentType = expert.CvContentType,
                SizeBytes = expert.CvSizeBytes.Value,
                UploadedAt = uploadedAt,
            }
        );
    }

    /// <summary>
    /// Reads the authenticated expert's uploaded CV document.
    /// </summary>
    public async Task<
        ServiceResponse<(byte[] Bytes, string ContentType, string FileName)>
    > GetMyCvAsync(string userId)
    {
        var expert = await dbContext.ExpertProfiles.FirstOrDefaultAsync(e => e.UserId == userId);
        return await ReadCvAsync(
            expert,
            cvStorage,
            ServiceResponseMessages.ExpertProfileNotFound
        );
    }

    /// <summary>
    /// Shared helper to read an expert's stored CV bytes and metadata.
    /// </summary>
    public static async Task<
        ServiceResponse<(byte[] Bytes, string ContentType, string FileName)>
    > ReadCvAsync(
        ExpertProfile? expert,
        IExpertCvStorage cvStorage,
        string expertNotFoundMessage
    )
    {
        if (expert is null)
            return ServiceResponse<(byte[], string, string)>.Failure(
                ServiceResponseStatusCodes.NotFound,
                expertNotFoundMessage
            );

        if (string.IsNullOrWhiteSpace(expert.CvStoragePath))
            return ServiceResponse<(byte[], string, string)>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.CvNotFound
            );

        var bytes = await cvStorage.ReadAsync(expert.CvStoragePath);
        if (bytes is null)
            return ServiceResponse<(byte[], string, string)>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.CvFileIsMissing
            );

        return ServiceResponse<(byte[], string, string)>.Success(
            (
                bytes,
                string.IsNullOrWhiteSpace(expert.CvContentType)
                    ? "application/octet-stream"
                    : expert.CvContentType,
                string.IsNullOrWhiteSpace(expert.CvFileName) ? "cv" : expert.CvFileName
            )
        );
    }

    /// <summary>
    /// Maps to Dto as part of the expert Service workflow.
    /// </summary>
    public static ExpertDto MapToDto(ExpertProfile e)
    {
        var dto = new ExpertDto();
        PopulateBaseDto(e, dto);
        return dto;
    }

    /// <summary>
    /// Populates shared expert profile fields onto a target <see cref="ExpertDto"/> instance.
    /// </summary>
    public static void PopulateBaseDto(ExpertProfile e, ExpertDto target)
    {
        target.Id = e.Id;
        target.UserId = e.UserId;
        target.Name = new LocalizedTextDto
        {
            Ar = string.IsNullOrWhiteSpace(e.NameAr) ? e.User.FullName : e.NameAr,
            En = string.IsNullOrWhiteSpace(e.NameEn) ? e.User.FullName : e.NameEn,
        };
        target.Bio = e.Bio;
        target.ExperienceYears = e.ExperienceYears;
        target.ApprovalStatus = e.ApprovalStatus.ToString();
        target.IsAvailable = e.IsAvailable;
        target.IsOnline = e.IsOnline;
        target.ConsultationPrice = new MoneyDto
        {
            Amount = e.ConsultationPrice,
            Currency = e.Currency,
        };
        target.Rating = Math.Round(e.Rating, 2);
        target.ConsultationCount = e.ConsultationCount;
        target.Specialties = e.ExpertSpecialties.Select(es => es.Specialty.Code).ToList();
    }
}
