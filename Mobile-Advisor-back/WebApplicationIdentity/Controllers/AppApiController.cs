using System.Security.Claims;
using System.Text.RegularExpressions;
using BLL.DTOs.Authentication;
using BLL.DTOs.MobileAdvisor;
using BLL.Services.Authentication;
using BLL.Services.MobileAdvisor;
using BLL.Services.MobileAdvisor.ConsultationService;
using BLL.Services.Payments;
using Google.Apis.Auth;
using DAL.Data;
using DAL.Entities;
using DAL.Enums.Consultations;
using DAL.Enums.Experts;
using DAL.Enums.Payments;
using DAL.Role;
using DAL.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using WebApplicationIdentity.Hubs;

namespace WebApplicationIdentity.Controllers;

/// <summary>
/// API adapter for the existing React experience. It keeps presentation concerns in the
/// frontend while enforcing account, consultation, file, and payment rules on the server.
/// </summary>
[Route("api/v1/app")]
public sealed class AppApiController(
    IAuthService authService,
    IConsultationService consultationService,
    IAdminService adminService,
    IExpertCvStorage cvStorage,
    IPaymobService paymobService,
    IConsultationAttachmentStorage attachmentStorage,
    AppDbContext dbContext,
    UserManager<AppUser> userManager,
    IHubContext<ConsultationChatHub> chatHub,
    IConfiguration configuration,
    IJwtTokenGenerator jwtTokenGenerator
) : BaseApiController
{
    private static readonly Regex EgyptianPhone = new("^\\d{11}$", RegexOptions.Compiled);
    private const long MaxChatMediaSize = 2 * 1024 * 1024;
    private static readonly HashSet<string> ChatMediaTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp", "image/gif",
        "audio/webm", "audio/ogg", "audio/opus", "audio/mp4", "audio/mpeg", "audio/wav",
    };
    private static readonly HashSet<string> ChatMediaExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif", ".webm", ".ogg", ".opus", ".m4a", ".mp3", ".wav",
    };
    private static readonly HashSet<string> ApplicationProofTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf", "application/msword",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "image/jpeg", "image/png",
    };

    [HttpPost("auth/register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] AppRegisterDto request)
    {
        if (!EgyptianPhone.IsMatch(request.Phone ?? string.Empty))
            return BadRequest(new { message = "Phone number must contain 11 digits." });

        var names = (request.Name ?? string.Empty).Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var registration = await authService.RegisterAsync(new RegisterDto
        {
            FirstName = names.FirstOrDefault() ?? string.Empty,
            LastName = names.Length > 1 ? names[1] : string.Empty,
            Email = request.Email,
            Password = request.Password,
            PhoneNumber = request.Phone ?? string.Empty,
            Role = string.Equals(request.Role, "expert", StringComparison.OrdinalIgnoreCase)
                ? AppRolesExtensions.Expert
                : AppRolesExtensions.Customer,
        });
        if (!registration.IsSuccess)
            return StatusCode(registration.StatusCode, new { message = registration.ErrorMessage });

        var login = await authService.LoginAsync(new LoginDto
        {
            Email = request.Email,
            Password = request.Password,
            RememberMe = true,
        });
        return login.IsSuccess && login.Data is not null
            ? Ok(await ToAppSessionAsync(login.Data))
            : StatusCode(login.StatusCode, new { message = login.ErrorMessage });
    }

    [HttpPost("auth/login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginDto request)
    {
        var result = await authService.LoginAsync(request);
        return result.IsSuccess && result.Data is not null
            ? Ok(await ToAppSessionAsync(result.Data))
            : StatusCode(result.StatusCode, new { message = result.ErrorMessage });
    }

    [HttpPost("auth/google")]
    [AllowAnonymous]
    public async Task<IActionResult> GoogleLogin([FromBody] AppGoogleLoginDto request)
    {
        var clientId = configuration["Google:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "Google sign-in is not configured. Set Google:ClientId on the server.",
            });

        if (string.IsNullOrWhiteSpace(request.Credential) || request.Credential.Length > 12000)
            return BadRequest(new { message = "A valid Google credential is required." });

        GoogleJsonWebSignature.Payload googleUser;
        try
        {
            googleUser = await GoogleJsonWebSignature.ValidateAsync(
                request.Credential,
                new GoogleJsonWebSignature.ValidationSettings { Audience = [clientId] }
            );
        }
        catch (InvalidJwtException)
        {
            return Unauthorized(new { message = "Google could not verify this sign-in. Try again." });
        }

        var email = googleUser.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(googleUser.Subject)
            || string.IsNullOrWhiteSpace(email)
            || !googleUser.EmailVerified)
            return Unauthorized(new { message = "A verified Google email is required." });

        var user = await userManager.FindByLoginAsync("Google", googleUser.Subject);
        if (user is null)
        {
            user = await userManager.FindByEmailAsync(email);
            if (user is not null)
            {
                if (!IsGoogleEmailAuthoritative(googleUser))
                    return Conflict(new
                    {
                        message = "This email is already registered. Sign in with your password before linking Google.",
                    });
                if (!user.IsActive) return Forbid();

                var linkResult = await userManager.AddLoginAsync(
                    user,
                    new UserLoginInfo("Google", googleUser.Subject, "Google")
                );
                if (!linkResult.Succeeded)
                    return Conflict(new { message = "This Google account is already linked to another user." });
            }
            else
            {
                var names = (googleUser.Name ?? email.Split('@')[0])
                    .Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                user = new AppUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FirstName = googleUser.GivenName?.Trim() is { Length: > 0 } firstName
                        ? firstName
                        : names.FirstOrDefault() ?? email.Split('@')[0],
                    LastName = googleUser.FamilyName?.Trim() ?? (names.Length > 1 ? names[1] : string.Empty),
                    IsActive = true,
                };

                var createResult = await userManager.CreateAsync(user);
                if (!createResult.Succeeded)
                    return Conflict(new { message = "Could not create the account for this Google user." });

                var loginResult = await userManager.AddLoginAsync(
                    user,
                    new UserLoginInfo("Google", googleUser.Subject, "Google")
                );
                var roleResult = loginResult.Succeeded
                    ? await userManager.AddToRoleAsync(user, AppRolesExtensions.Customer)
                    : loginResult;
                if (!loginResult.Succeeded || !roleResult.Succeeded)
                {
                    await userManager.DeleteAsync(user);
                    return StatusCode(StatusCodes.Status500InternalServerError, new
                    {
                        message = "Could not finish setting up the Google account.",
                    });
                }
            }
        }

        if (!user.IsActive) return Forbid();
        var (token, expiresAt) = await jwtTokenGenerator.GenerateTokenAsync(user);
        var roles = await userManager.GetRolesAsync(user);
        return Ok(new
        {
            accessToken = token,
            expiresAt,
            user = new
            {
                id = user.Id,
                email = user.Email,
                name = user.FullName,
                phone = user.PhoneNumber ?? string.Empty,
                role = MapRole(roles),
            },
        });
    }

    [HttpPost("auth/password-reset/request")]
    [AllowAnonymous]
    public IActionResult RequestPasswordReset([FromBody] AppPasswordResetRequestDto request) =>
        StatusCode(StatusCodes.Status503ServiceUnavailable, new
        {
            message = "Password reset SMS is unavailable until an SMS provider is configured on the server.",
        });

    [HttpPost("auth/password-reset/confirm")]
    [AllowAnonymous]
    public IActionResult ConfirmPasswordReset([FromBody] AppPasswordResetConfirmDto request) =>
        StatusCode(StatusCodes.Status503ServiceUnavailable, new
        {
            message = "Password reset SMS is unavailable until an SMS provider is configured on the server.",
        });

    [HttpPost("expert-applications")]
    [Authorize(Roles = AppRolesExtensions.Expert)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> SubmitExpertApplication([FromForm] AppExpertApplicationDto request)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Specialty) || string.IsNullOrWhiteSpace(request.Capabilities)
            || string.IsNullOrWhiteSpace(request.QuestionAnswer) || request.QuestionAnswer.Trim().Length < 80)
            return BadRequest(new { message = "Complete all application fields and provide an answer of at least 80 characters." });
        if (!TryValidateApplicationFile(request.Cv, 5 * 1024 * 1024, allowImages: false))
            return BadRequest(new { message = "CV must be a PDF, DOC, or DOCX file no larger than 5 MB." });
        if (request.Proof is not null && !TryValidateApplicationFile(request.Proof, 5 * 1024 * 1024, allowImages: true))
            return BadRequest(new { message = "Proof must be a PDF, DOC, DOCX, JPG, or PNG file no larger than 5 MB." });

        var profile = await dbContext.ExpertProfiles.Include(e => e.ExpertSpecialties)
            .FirstOrDefaultAsync(e => e.UserId == userId);
        if (profile is null)
        {
            var user = await userManager.FindByIdAsync(userId);
            if (user is null) return Unauthorized();
            profile = new ExpertProfile
            {
                UserId = userId,
                NameAr = request.Name.Trim(),
                NameEn = request.Name.Trim(),
                ApprovalStatus = ExpertApprovalStatus.Pending,
                IsAvailable = false,
                IsOnline = false,
            };
            dbContext.ExpertProfiles.Add(profile);
            await dbContext.SaveChangesAsync();
            profile = await dbContext.ExpertProfiles.Include(e => e.ExpertSpecialties)
                .FirstAsync(e => e.UserId == userId);
        }
        if (profile.ApprovalStatus == ExpertApprovalStatus.Approved)
            return Conflict(new { message = "This expert account is already approved." });

        var previousCv = profile.CvStoragePath;
        var previousProof = profile.ProofStoragePath;
        profile.CvStoragePath = await cvStorage.SaveAsync(profile.Id, request.Cv, HttpContext.RequestAborted);
        profile.CvFileName = Path.GetFileName(request.Cv.FileName);
        profile.CvContentType = request.Cv.ContentType;
        profile.CvSizeBytes = request.Cv.Length;
        profile.CvUploadedAt = DateTime.UtcNow;
        if (request.Proof is not null)
        {
            profile.ProofStoragePath = await cvStorage.SaveAsync(profile.Id, request.Proof, HttpContext.RequestAborted);
            profile.ProofFileName = Path.GetFileName(request.Proof.FileName);
            profile.ProofContentType = request.Proof.ContentType;
            profile.ProofSizeBytes = request.Proof.Length;
        }
        profile.NameAr = request.Name.Trim();
        profile.NameEn = request.Name.Trim();
        profile.ExperienceYears = request.YearsExperience;
        profile.Capabilities = request.Capabilities.Trim();
        profile.ApplicationAnswer = request.QuestionAnswer.Trim();
        profile.ApprovalStatus = ExpertApprovalStatus.Pending;
        profile.IsAvailable = false;
        profile.IsOnline = false;
        profile.RejectionReason = null;
        profile.ReviewedAt = null;
        profile.ReviewedByAdminId = null;
        await SetExpertSpecialtyAsync(profile, request.Specialty);
        await dbContext.SaveChangesAsync();
        if (!string.IsNullOrWhiteSpace(previousCv)) await cvStorage.DeleteAsync(previousCv);
        if (request.Proof is not null && !string.IsNullOrWhiteSpace(previousProof)) await cvStorage.DeleteAsync(previousProof);
        return Ok(new { id = (await userManager.FindByIdAsync(userId))?.Email ?? userId, status = "pending" });
    }

    [HttpPatch("admin/expert-applications/{id}")]
    [Authorize(Roles = AppRolesExtensions.Admin)]
    public async Task<IActionResult> ReviewExpertApplication(string id, [FromBody] AppApplicationReviewDto request)
    {
        var profile = await FindExpertProfileAsync(id);
        if (profile is null) return NotFound(new { message = "Expert application was not found." });
        if (request.Status is not ("approved" or "rejected"))
            return BadRequest(new { message = "Status must be approved or rejected." });
        var result = await adminService.SetExpertApprovalAsync(profile.Id, new ExpertApprovalDto
        {
            Approved = request.Status == "approved",
            RejectionReason = request.Reason,
        }, User.FindFirstValue(ClaimTypes.NameIdentifier));
        if (!result.IsSuccess || result.Data is null)
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        var updated = await FindExpertProfileAsync(id);
        return Ok(new
        {
            application = updated is null ? null : MapApplication(updated),
            expert = updated is not null && updated.ApprovalStatus == ExpertApprovalStatus.Approved ? MapExpert(updated) : null,
        });
    }

    [HttpGet("admin/expert-applications/{expertId:int}/files/{kind}")]
    [Authorize(Roles = AppRolesExtensions.Admin)]
    public async Task<IActionResult> GetExpertApplicationFile(int expertId, string kind, CancellationToken cancellationToken)
    {
        var profile = await dbContext.ExpertProfiles.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == expertId, cancellationToken);
        if (profile is null) return NotFound();

        var file = kind.ToLowerInvariant() switch
        {
            "cv" => (profile.CvStoragePath, profile.CvContentType, profile.CvFileName),
            "proof" => (profile.ProofStoragePath, profile.ProofContentType, profile.ProofFileName),
            _ => ((string?)null, null, null),
        };
        if (string.IsNullOrWhiteSpace(file.Item1) || string.IsNullOrWhiteSpace(file.Item2)) return NotFound();
        var bytes = await cvStorage.ReadAsync(file.Item1, cancellationToken);
        if (bytes is null) return NotFound();

        Response.Headers.XContentTypeOptions = "nosniff";
        var disposition = new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue("inline");
        if (!string.IsNullOrWhiteSpace(file.Item3)) disposition.SetHttpFileName(file.Item3);
        Response.Headers.ContentDisposition = disposition.ToString();
        return File(bytes, file.Item2);
    }

    [HttpDelete("admin/expert-applications/{id}")]
    [Authorize(Roles = AppRolesExtensions.Admin)]
    public async Task<IActionResult> DeleteExpertApplication(string id)
    {
        var profile = await FindExpertProfileAsync(id);
        if (profile is null) return NotFound(new { message = "Expert application was not found." });
        if (await dbContext.Consultations.AnyAsync(c => c.ExpertId == profile.Id))
            return Conflict(new { message = "This expert has consultation history and cannot be deleted. Set the profile unavailable instead." });
        if (!string.IsNullOrWhiteSpace(profile.CvStoragePath)) await cvStorage.DeleteAsync(profile.CvStoragePath);
        if (!string.IsNullOrWhiteSpace(profile.ProofStoragePath)) await cvStorage.DeleteAsync(profile.ProofStoragePath);
        dbContext.ExpertProfiles.Remove(profile);
        await dbContext.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("experts")]
    [Authorize(Roles = AppRolesExtensions.Admin)]
    public async Task<IActionResult> CreateExpert([FromBody] AppExpertCreateDto request)
    {
        if (request.Price < 0 || request.Price > 1000)
            return BadRequest(new { message = "Expert price must be between 0 and 1,000 EGP." });
        var registration = await authService.RegisterAsync(new RegisterDto
        {
            FirstName = request.Name.Trim().Split(' ', 2)[0],
            LastName = request.Name.Trim().Split(' ', 2).Skip(1).FirstOrDefault() ?? string.Empty,
            Email = request.Email,
            Password = request.Password,
            PhoneNumber = request.Phone,
            Role = AppRolesExtensions.Expert,
        });
        if (!registration.IsSuccess)
            return StatusCode(registration.StatusCode, new { message = registration.ErrorMessage });
        var profile = await dbContext.ExpertProfiles.Include(e => e.ExpertSpecialties)
            .FirstAsync(e => e.UserId == registration.Data!.Id);
        profile.ApprovalStatus = ExpertApprovalStatus.Approved;
        profile.IsAvailable = request.Price > 0;
        profile.IsOnline = false;
        profile.ConsultationPrice = request.Price;
        profile.Capabilities = request.Capabilities?.Trim() ?? string.Empty;
        await SetExpertSpecialtyAsync(profile, request.Specialty);
        await dbContext.SaveChangesAsync();
        var created = await FindExpertProfileAsync(profile.UserId);
        return created is null
            ? StatusCode(500, new { message = "Created expert profile could not be loaded." })
            : Ok(MapExpert(created));
    }

    [HttpPatch("experts/{id}")]
    [Authorize]
    public async Task<IActionResult> UpdateExpert(string id, [FromBody] AppExpertUpdateDto request)
    {
        var isAdmin = User.IsInRole(AppRolesExtensions.Admin);
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await FindExpertProfileAsync(id);
        if (profile is null) return NotFound(new { message = "Expert profile was not found." });
        if (!isAdmin && profile.UserId != userId) return Forbid();
        if (!isAdmin && (request.Price.HasValue || request.Active.HasValue || request.RequiresPricing.HasValue))
            return Forbid();
        if (request.Price is < 0 or > 1000)
            return BadRequest(new { message = "Expert price must be between 0 and 1,000 EGP." });
        if (request.Specialty is not null) await SetExpertSpecialtyAsync(profile, request.Specialty);
        if (request.Capabilities is not null) profile.Capabilities = request.Capabilities.Trim();
        if (request.Price.HasValue) profile.ConsultationPrice = request.Price.Value;
        if (request.Active.HasValue) profile.IsAvailable = request.Active.Value;
        if (request.RequiresPricing == false && profile.ConsultationPrice > 0) profile.IsAvailable = true;
        if (request.RequiresPricing == true) profile.IsAvailable = false;
        await dbContext.SaveChangesAsync();
        var updated = await FindExpertProfileAsync(id);
        return Ok(new { expert = updated is null ? null : MapExpert(updated) });
    }

    [HttpPatch("admin/users/{id}")]
    [Authorize(Roles = AppRolesExtensions.Admin)]
    public async Task<IActionResult> UpdateUser(string id, [FromBody] AppUserUpdateDto request)
    {
        if (!request.Active.HasValue) return BadRequest(new { message = "Active status is required." });
        var result = await adminService.SetUserActiveStatusAsync(id, request.Active.Value);
        return result.IsSuccess ? NoContent() : StatusCode(result.StatusCode, new { message = result.ErrorMessage });
    }

    [HttpDelete("admin/users/{id}")]
    [Authorize(Roles = AppRolesExtensions.Admin)]
    public async Task<IActionResult> DeleteUser(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) user = await userManager.FindByEmailAsync(id);
        if (user is null) return NotFound(new { message = "User was not found." });
        var userId = user.Id;
        var expertId = await dbContext.ExpertProfiles.Where(e => e.UserId == userId).Select(e => (int?)e.Id).FirstOrDefaultAsync();
        var hasHistory = await dbContext.Consultations.AnyAsync(c => c.CustomerId == userId || (expertId.HasValue && c.ExpertId == expertId))
            || await dbContext.Reviews.AnyAsync(r => r.CustomerId == userId || (expertId.HasValue && r.ExpertId == expertId))
            || await dbContext.Reports.AnyAsync(r => r.ReporterId == userId);
        if (hasHistory)
            return Conflict(new { message = "This account has consultation or review history. Deactivate it to preserve financial and audit records." });
        if (User.FindFirstValue(ClaimTypes.NameIdentifier) == userId)
            return Conflict(new { message = "You cannot delete your current account." });
        if (expertId.HasValue)
        {
            var profile = await dbContext.ExpertProfiles.FirstAsync(e => e.Id == expertId.Value);
            if (!string.IsNullOrWhiteSpace(profile.CvStoragePath)) await cvStorage.DeleteAsync(profile.CvStoragePath);
            if (!string.IsNullOrWhiteSpace(profile.ProofStoragePath)) await cvStorage.DeleteAsync(profile.ProofStoragePath);
            dbContext.ExpertProfiles.Remove(profile);
            await dbContext.SaveChangesAsync();
        }
        var deleted = await userManager.DeleteAsync(user);
        return deleted.Succeeded ? NoContent()
            : Conflict(new { message = string.Join("; ", deleted.Errors.Select(e => e.Description)) });
    }

    [HttpGet("workspace")]
    [HttpGet("admin/dashboard")]
    [Authorize]
    public async Task<IActionResult> Workspace()
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var isAdmin = User.IsInRole(AppRolesExtensions.Admin);
        var isExpert = User.IsInRole(AppRolesExtensions.Expert);

        var consultationsQuery = dbContext.Consultations.AsNoTracking()
            .Include(c => c.Customer)
            .Include(c => c.Expert).ThenInclude(e => e!.User)
            .Include(c => c.Expert).ThenInclude(e => e!.ExpertSpecialties).ThenInclude(es => es.Specialty)
            .Include(c => c.Payments)
            .Include(c => c.Review)
            .Include(c => c.Messages)
            .Include(c => c.Attachments);
        var consultations = await consultationsQuery
            .Where(c => isAdmin || c.CustomerId == userId || (c.Expert != null && c.Expert.UserId == userId))
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        var expertProfiles = await dbContext.ExpertProfiles.AsNoTracking()
            .Include(e => e.User)
            .Include(e => e.ExpertSpecialties).ThenInclude(es => es.Specialty)
            .Include(e => e.Reviews)
            .Where(e => (isAdmin || e.ApprovalStatus == ExpertApprovalStatus.Approved)
                && (e.ApprovalStatus == ExpertApprovalStatus.Approved || isAdmin || e.UserId == userId))
            .OrderByDescending(e => e.Rating)
            .ToListAsync();

        var expertApplications = isAdmin
            ? expertProfiles.Select(MapApplication).ToList()
            : expertProfiles.Where(e => e.UserId == userId).Select(MapApplication).ToList();
        var experts = expertProfiles
            .Where(e => e.ApprovalStatus == ExpertApprovalStatus.Approved || isAdmin)
            .Select(MapExpert)
            .ToList();

        var messages = consultations
            .Where(c => isAdmin || ConsultationChatAccess.CanRead(c))
            .SelectMany(c => c.Messages.Select(m => MapMessage(c, m)))
            .ToList();
        var paymentsQuery = dbContext.Payments.AsNoTracking()
            .Include(p => p.Consultation).ThenInclude(c => c.Customer)
            .Include(p => p.Consultation).ThenInclude(c => c.Expert).ThenInclude(e => e!.User);
        var payments = isAdmin
            ? await paymentsQuery.OrderByDescending(p => p.CreatedAt).Select(p => MapPayment(p)).ToListAsync()
            : await paymentsQuery.Where(p => p.Consultation.CustomerId == userId
                    || (p.Consultation.Expert != null && p.Consultation.Expert.UserId == userId))
                .OrderByDescending(p => p.CreatedAt).Select(p => MapPayment(p)).ToListAsync();

        var users = new List<object>();
        if (isAdmin)
        {
            var appUsers = await userManager.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync();
            foreach (var user in appUsers)
            {
                var roles = await userManager.GetRolesAsync(user);
                users.Add(new
                {
                    id = user.Id,
                    email = user.Email ?? string.Empty,
                    name = user.FullName,
                    phone = user.PhoneNumber ?? string.Empty,
                    role = MapRole(roles),
                    active = user.IsActive,
                });
            }
        }

        return Ok(new
        {
            users,
            experts,
            consultations = consultations.Select(MapConsultation).ToList(),
            messages,
            expertApplications,
            payments,
            payouts = Array.Empty<object>(),
        });
    }

    [HttpPost("consultations")]
    [Authorize(Roles = AppRolesExtensions.Customer)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> CreateConsultation([FromForm] AppConsultationRequestDto request)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await consultationService.CreateRequestAsync(userId, new CreateConsultationRequestDto
        {
            Type = request.Type,
            Model = request.Model,
            Budget = request.Budget ?? request.AskingPrice,
            AskingPrice = request.AskingPrice,
            Usage = request.Usage,
            Topic = request.Topic,
            Condition = request.Condition,
            Requirements = request.Details,
            Question = string.Equals(request.Type, "general", StringComparison.OrdinalIgnoreCase)
                ? request.Details : null,
            Photos = request.Photos,
        });
        if (!result.IsSuccess || result.Data is null)
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });

        var entity = await LoadConsultationAsync(result.Data.Id);
        if (entity is null) return StatusCode(500, new { message = "Created consultation could not be loaded." });
        entity.Usage = request.Usage?.Trim();
        entity.Topic = request.Topic?.Trim();
        entity.AskingPrice = request.AskingPrice;
        await dbContext.SaveChangesAsync();
        return Ok(MapConsultation(entity));
    }

    [HttpPatch("consultations/{id:guid}")]
    [Authorize]
    public async Task<IActionResult> UpdateConsultation(Guid id, [FromBody] AppConsultationUpdateDto request)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var isAdmin = User.IsInRole(AppRolesExtensions.Admin);
        var access = await consultationService.GetConsultationAsync(id, userId, isAdmin);
        if (!access.IsSuccess || access.Data is null)
            return StatusCode(access.StatusCode, new { message = access.ErrorMessage });

        if (!string.IsNullOrWhiteSpace(request.ExpertId))
        {
            var expert = await dbContext.ExpertProfiles.FirstOrDefaultAsync(e =>
                e.UserId == request.ExpertId || e.User.Email == request.ExpertEmail
                || e.Id.ToString() == request.ExpertId);
            if (expert is null) return NotFound(new { message = "Expert was not found." });
            var assignment = await consultationService.AssignExpertAsync(userId, new AssignExpertDto
            {
                RequestId = id,
                ExpertId = expert.Id,
            });
            if (!assignment.IsSuccess)
                return StatusCode(assignment.StatusCode, new { message = assignment.ErrorMessage });
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var target = request.Status.Trim();
            if (target == "بانتظار دفع العميل")
            {
                var accepted = await consultationService.ExpertReviewAsync(id, userId, new ExpertReviewDto { Accepted = true });
                if (!accepted.IsSuccess)
                    return StatusCode(accepted.StatusCode, new { message = accepted.ErrorMessage });
                var consultation = await dbContext.Consultations.AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == id);
                if (consultation is null) return NotFound(new { message = "Consultation was not found." });
                if (consultation.AgreedPrice > 0m)
                {
                    var approved = await consultationService.CustomerApprovePriceAsync(id, consultation.CustomerId,
                        new CustomerPriceApprovalDto { Approved = true });
                    if (!approved.IsSuccess)
                        return StatusCode(approved.StatusCode, new { message = approved.ErrorMessage });
                }
            }
            else if (target == "بانتظار تأكيد العميل")
            {
                var consultation = await dbContext.Consultations.Include(c => c.Expert)
                    .FirstOrDefaultAsync(c => c.Id == id);
                if (consultation is null) return NotFound(new { message = "Consultation was not found." });
                if (consultation.Expert?.UserId != userId || consultation.Status != ConsultationStatus.InProgress)
                    return Forbid();
                consultation.Status = ConsultationStatus.AwaitingCustomerCompletion;
                consultation.UpdatedAt = DateTime.UtcNow;
                await dbContext.SaveChangesAsync();
            }
            else if (target == "نشطة")
            {
                var consultation = await dbContext.Consultations.FirstOrDefaultAsync(c => c.Id == id);
                if (consultation is null) return NotFound(new { message = "Consultation was not found." });
                if (consultation.CustomerId != userId || consultation.Status != ConsultationStatus.AwaitingCustomerCompletion)
                    return Forbid();
                consultation.Status = ConsultationStatus.InProgress;
                consultation.UpdatedAt = DateTime.UtcNow;
                await dbContext.SaveChangesAsync();
            }
            else if (target == "مكتملة")
            {
                var consultation = await dbContext.Consultations.FirstOrDefaultAsync(c => c.Id == id);
                if (consultation?.Status == ConsultationStatus.AwaitingCustomerCompletion
                    && consultation.CustomerId == userId)
                {
                    consultation.Status = ConsultationStatus.InProgress;
                    await dbContext.SaveChangesAsync();
                }
                var completed = await consultationService.CompleteConsultationAsync(id, userId,
                    User.IsInRole(AppRolesExtensions.Admin));
                if (!completed.IsSuccess)
                    return StatusCode(completed.StatusCode, new { message = completed.ErrorMessage });
            }
            else if (target == "ملغاة")
            {
                var cancelled = await consultationService.CancelConsultationAsync(id, userId,
                    isAdmin);
                if (!cancelled.IsSuccess)
                    return StatusCode(cancelled.StatusCode, new { message = cancelled.ErrorMessage });
            }
            else if (target == "بانتظار رد الخبير" && !string.IsNullOrWhiteSpace(request.ExpertId))
            {
                // AssignExpertAsync already moved the request into this state.
            }
            else if (isAdmin && TryParseAppStatus(target, out var adminStatus))
            {
                var consultation = await dbContext.Consultations.FirstOrDefaultAsync(c => c.Id == id);
                if (consultation is null) return NotFound(new { message = "Consultation was not found." });
                consultation.Status = adminStatus;
                consultation.UpdatedAt = DateTime.UtcNow;
                await dbContext.SaveChangesAsync();
            }
            else
            {
                return BadRequest(new { message = "This status change is not allowed." });
            }
        }

        var updated = await LoadConsultationAsync(id);
        if (updated is null) return NotFound(new { message = "Consultation was not found." });
        await NotifyConsultationStatusAsync(updated);
        return Ok(MapConsultation(updated));
    }

    [HttpPost("consultations/{id:guid}/messages")]
    [Authorize]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> SendMessage(Guid id, [FromForm] AppSendMessageDto request)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var consultation = await dbContext.Consultations.Include(c => c.Expert).Include(c => c.Messages).Include(c => c.Payments)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (consultation is null) return NotFound(new { message = "Consultation was not found." });
        var isCustomer = consultation.CustomerId == userId;
        var isExpert = consultation.Expert?.UserId == userId;
        if (!isCustomer && !isExpert) return Forbid();
        if (!ConsultationChatAccess.CanSend(consultation))
            return Conflict(new { message = "This consultation is not open for messages until payment is confirmed." });
        if (string.IsNullOrWhiteSpace(request.Text) && request.Attachment is null)
            return BadRequest(new { message = "Add text or an image/audio attachment." });
        if (request.Text?.Length > 2000) return BadRequest(new { message = "Message text cannot exceed 2,000 characters." });

        string? mediaPath = null;
        string? mediaType = null;
        string? mediaName = null;
        if (request.Attachment is not null)
        {
            var file = request.Attachment;
            var extension = Path.GetExtension(file.FileName);
            var contentType = file.ContentType.Split(';', 2)[0].Trim();
            if (file.Length <= 0 || file.Length > MaxChatMediaSize
                || !ChatMediaTypes.Contains(contentType) || !ChatMediaExtensions.Contains(extension))
                return BadRequest(new { message = "Only supported image or audio files up to 2 MB are accepted." });
            mediaPath = await attachmentStorage.SaveAsync(id, file, HttpContext.RequestAborted);
            mediaType = contentType;
            mediaName = Path.GetFileName(file.FileName);
        }

        var message = new Message
        {
            ConsultationId = id,
            SenderId = userId,
            SenderRole = isExpert ? "expert" : "customer",
            Text = request.Text?.Trim() ?? string.Empty,
            MediaStoragePath = mediaPath,
            MediaContentType = mediaType,
            MediaName = mediaName,
            SentAt = DateTime.UtcNow,
        };
        dbContext.Messages.Add(message);
        consultation.UpdatedAt = message.SentAt;
        await dbContext.SaveChangesAsync();
        var dto = MapMessage(consultation, message);
        await chatHub.Clients.Group(ConsultationChatHub.GetGroupName(id.ToString()))
            .SendAsync("ReceiveMessage", dto, HttpContext.RequestAborted);
        return Ok(dto);
    }

    [HttpGet("consultations/{id:guid}/attachments/{attachmentId:guid}")]
    [Authorize]
    public async Task<IActionResult> GetConsultationAttachment(Guid id, Guid attachmentId)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await consultationService.GetAttachmentAsync(
            id, attachmentId, userId, User.IsInRole(AppRolesExtensions.Admin));
        if (!result.IsSuccess)
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });

        Response.Headers.XContentTypeOptions = "nosniff";
        var disposition = new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName(result.Data.FileName);
        Response.Headers.ContentDisposition = disposition.ToString();
        return File(result.Data.Bytes, result.Data.ContentType);
    }

    [HttpGet("consultations/{id:guid}/messages/{messageId:guid}/media")]
    [Authorize]
    public async Task<IActionResult> GetMessageMedia(Guid id, Guid messageId)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var consultation = await dbContext.Consultations
            .Include(c => c.Expert)
            .Include(c => c.Payments)
            .FirstOrDefaultAsync(c => c.Id == id
                && (c.CustomerId == userId || (c.Expert != null && c.Expert.UserId == userId)));
        if (consultation is null)
            return NotFound();
        if (!ConsultationChatAccess.CanRead(consultation))
            return Conflict(new { message = "Payment must be confirmed before opening this consultation's messages." });
        var message = await dbContext.Messages.AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == messageId && m.ConsultationId == id);
        if (message is null || string.IsNullOrWhiteSpace(message.MediaStoragePath) || string.IsNullOrWhiteSpace(message.MediaContentType))
            return NotFound();
        var bytes = await attachmentStorage.ReadAsync(message.MediaStoragePath, HttpContext.RequestAborted);
        if (bytes is null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(bytes, message.MediaContentType);
    }

    [HttpPost("experts/{id}/reviews")]
    [Authorize(Roles = AppRolesExtensions.Customer)]
    public async Task<IActionResult> RateExpert(string id, [FromBody] AppRatingDto request)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (!Guid.TryParse(request.ConsultationId, out var consultationId))
            return BadRequest(new { message = "Invalid consultation id." });
        var expert = await FindExpertProfileAsync(id);
        if (expert is null) return NotFound(new { message = "Expert profile was not found." });
        var assignedExpert = await dbContext.Consultations.AsNoTracking()
            .AnyAsync(c => c.Id == consultationId && c.ExpertId == expert.Id && c.CustomerId == userId);
        if (!assignedExpert) return Forbid();
        var result = await consultationService.SubmitRatingAsync(consultationId, userId,
            new SubmitRatingDto { Score = request.Rating });
        return result.IsSuccess ? Ok(await GetRatingSummaryAsync(consultationId))
            : StatusCode(result.StatusCode, new { message = result.ErrorMessage });
    }

    [HttpPost("admin/payments/{id:guid}/refund")]
    [Authorize(Roles = AppRolesExtensions.Admin)]
    public async Task<IActionResult> RequestRefund(Guid id, CancellationToken cancellationToken)
    {
        var payment = await dbContext.Payments.Include(p => p.Consultation)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (payment is null) return NotFound(new { message = "Payment was not found." });
        if (payment.Status != PaymentStatus.Succeeded || payment.IsMock)
            return Conflict(new { message = "Only successful Paymob payments can be refunded." });
        if (!long.TryParse(payment.ProviderTransactionId, out var transactionId))
            return Conflict(new { message = "Paymob has not supplied a refundable transaction ID for this payment." });
        var refund = await paymobService.RefundAsync(
            transactionId,
            checked((long)decimal.Round(payment.Amount * 100m, 0, MidpointRounding.AwayFromZero)),
            cancellationToken);
        if (!refund.IsSuccess || refund.Data is null)
            return StatusCode(refund.StatusCode, new { message = refund.ErrorMessage });
        payment.Status = PaymentStatus.RefundRequested;
        payment.CompletedAt = refund.Data.Pending ? null : payment.CompletedAt;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new
        {
            payment = MapPayment(payment),
            refundTransactionId = refund.Data.TransactionId,
            pending = refund.Data.Pending,
        });
    }

    private async Task<object> ToAppSessionAsync(AuthResponseDto auth)
    {
        var appUser = await userManager.FindByIdAsync(auth.User.Id);
        return new
        {
            accessToken = auth.Token,
            expiresAt = auth.ExpiresAt,
            user = new
            {
                id = auth.User.Id,
                email = auth.User.Email,
                name = auth.User.Name,
                phone = appUser?.PhoneNumber ?? string.Empty,
                role = MapRole(auth.User.Roles),
            },
        };
    }

    private static string MapRole(IList<string> roles) =>
        roles.Contains(AppRolesExtensions.Admin, StringComparer.OrdinalIgnoreCase) ? "admin"
        : roles.Contains(AppRolesExtensions.Expert, StringComparer.OrdinalIgnoreCase) ? "expert"
        : "client";

    private static bool IsGoogleEmailAuthoritative(GoogleJsonWebSignature.Payload googleUser) =>
        googleUser.Email!.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase)
        || !string.IsNullOrWhiteSpace(googleUser.HostedDomain);

    private async Task<Consultation?> LoadConsultationAsync(Guid id) => await dbContext.Consultations
        .Include(c => c.Customer)
        .Include(c => c.Expert).ThenInclude(e => e!.User)
        .Include(c => c.Expert).ThenInclude(e => e!.ExpertSpecialties).ThenInclude(es => es.Specialty)
        .Include(c => c.Payments)
        .Include(c => c.Review)
        .Include(c => c.Messages)
        .Include(c => c.Attachments)
        .FirstOrDefaultAsync(c => c.Id == id);

    private static object MapConsultation(Consultation c)
    {
        var latestPayment = c.Payments.OrderByDescending(p => p.CreatedAt).FirstOrDefault();
        var expert = c.Expert;
        var status = MapConsultationStatus(c.Status, expert is not null);
        return new
        {
            id = c.Id,
            title = c.Type switch
            {
                ConsultationType.Used => $"تقييم {c.Model}".Trim(),
                ConsultationType.General => $"استشارة عامة: {c.Topic ?? c.Question}".Trim(),
                _ => "ترشيح موبايل جديد",
            },
            type = c.Type.ToString().ToLowerInvariant(),
            status,
            budget = c.BudgetOrDesiredPrice,
            use = c.Usage,
            model = c.Model,
            askingPrice = c.AskingPrice,
            condition = c.ConditionDescription,
            topic = c.Topic ?? c.Question,
            details = c.Requirements,
            clientId = c.CustomerId,
            clientEmail = c.Customer.Email,
            clientName = c.Customer.FullName,
            expertId = expert?.UserId,
            expertEmail = expert?.User.Email,
            expertName = expert?.NameAr,
            expertPrice = c.AgreedPrice,
            currency = c.Currency,
            paymentStatus = latestPayment?.Status switch
            {
                PaymentStatus.Succeeded => "paid",
                PaymentStatus.Pending => "pending",
                PaymentStatus.Failed => "failed",
                PaymentStatus.RefundRequested => "refund_requested",
                PaymentStatus.Refunded => "refunded",
                _ => "unpaid",
            },
            paymentExpiresAt = c.PaymentExpiresAt,
            createdAt = c.CreatedAt,
            acceptedAt = c.Status is ConsultationStatus.AwaitingCustomerApproval or ConsultationStatus.AwaitingPayment
                or ConsultationStatus.PaymentFailed or ConsultationStatus.InProgress
                or ConsultationStatus.AwaitingCustomerCompletion or ConsultationStatus.Completed
                    ? c.UpdatedAt : (DateTime?)null,
            lastActivityAt = c.UpdatedAt,
            rated = c.Review is not null,
            attachments = c.Attachments.Select(a => new
            {
                id = a.Id,
                fileName = a.FileName,
                contentType = a.ContentType,
                fileSize = a.FileSize,
                mediaUrl = $"/api/v1/app/consultations/{c.Id}/attachments/{a.Id}",
            }).ToList(),
        };
    }

    private static object MapExpert(ExpertProfile e) => new
    {
        id = e.UserId,
        profileId = e.Id,
        email = e.User.Email ?? string.Empty,
        name = string.IsNullOrWhiteSpace(e.NameAr) ? e.User.FullName : e.NameAr,
        specialty = string.Join("، ", e.ExpertSpecialties.Select(s => s.Specialty.NameAr).Where(s => !string.IsNullOrWhiteSpace(s))),
        capabilities = e.Capabilities,
        price = e.ConsultationPrice,
        rating = e.Rating == 0 ? (double?)null : e.Rating,
        reviews = e.Reviews.Count(r => !r.IsHidden),
        active = e.ApprovalStatus == ExpertApprovalStatus.Approved && e.IsAvailable && e.User.IsActive,
        requiresPricing = e.ConsultationPrice <= 0,
    };

    private async Task<ExpertProfile?> FindExpertProfileAsync(string id) =>
        await dbContext.ExpertProfiles
            .Include(e => e.User)
            .Include(e => e.ExpertSpecialties).ThenInclude(es => es.Specialty)
            .Include(e => e.Reviews)
            .FirstOrDefaultAsync(e => e.UserId == id || e.User.Email == id
                || e.Id.ToString() == id);

    private async Task SetExpertSpecialtyAsync(ExpertProfile profile, string specialtyName)
    {
        var name = specialtyName.Trim();
        var code = Regex.Replace(name.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
        if (string.IsNullOrWhiteSpace(code)) code = $"expert-{Guid.NewGuid():N}"[..15];
        if (code.Length > 50) code = code[..50].TrimEnd('-');
        var specialty = await dbContext.Specialties.FirstOrDefaultAsync(s => s.Code == code);
        if (specialty is null)
        {
            specialty = new Specialty { Code = code, NameAr = name, NameEn = name };
            dbContext.Specialties.Add(specialty);
            await dbContext.SaveChangesAsync();
        }
        var links = await dbContext.ExpertSpecialties.Where(es => es.ExpertProfileId == profile.Id).ToListAsync();
        dbContext.ExpertSpecialties.RemoveRange(links);
        dbContext.ExpertSpecialties.Add(new ExpertSpecialty { ExpertProfileId = profile.Id, SpecialtyId = specialty.Id });
    }

    private static bool TryValidateApplicationFile(IFormFile? file, long maxBytes, bool allowImages)
    {
        if (file is null || file.Length <= 0 || file.Length > maxBytes) return false;
        var extension = Path.GetExtension(file.FileName);
        var allowedTypes = allowImages ? ApplicationProofTypes : new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "application/pdf", "application/msword",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        };
        var allowedExtensions = allowImages
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".pdf", ".doc", ".docx", ".jpg", ".jpeg", ".png" }
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".pdf", ".doc", ".docx" };
        var contentType = file.ContentType.Split(';', 2)[0].Trim();
        return allowedTypes.Contains(contentType) && allowedExtensions.Contains(extension);
    }

    private static object MapApplication(ExpertProfile e) => new
    {
        id = e.User.Email ?? e.UserId,
        expertId = e.Id,
        userId = e.UserId,
        email = e.User.Email ?? string.Empty,
        name = string.IsNullOrWhiteSpace(e.NameAr) ? e.User.FullName : e.NameAr,
        phone = e.User.PhoneNumber ?? string.Empty,
        specialty = string.Join("، ", e.ExpertSpecialties.Select(s => s.Specialty.NameAr).Where(s => !string.IsNullOrWhiteSpace(s))),
        capabilities = e.Capabilities,
        questionAnswer = e.ApplicationAnswer,
        yearsExperience = e.ExperienceYears,
        status = e.ApprovalStatus.ToString().ToLowerInvariant(),
        rejectionReason = e.RejectionReason ?? string.Empty,
        cvName = e.CvFileName ?? string.Empty,
        proofName = e.ProofFileName ?? string.Empty,
        createdAt = e.CreatedAt,
        reviewedAt = e.ReviewedAt,
    };

    private static object MapMessage(Consultation c, Message m)
    {
        var sender = m.SenderRole.Equals("expert", StringComparison.OrdinalIgnoreCase)
            ? c.Expert?.NameAr ?? "الخبير"
            : c.Customer.FullName;
        return new
        {
            id = m.Id,
            consultationId = m.ConsultationId,
            senderId = m.SenderId,
            senderRole = m.SenderRole == "expert" ? "expert" : "client",
            senderName = sender,
            text = m.Text,
            mediaUrl = string.IsNullOrWhiteSpace(m.MediaStoragePath)
                ? null : $"/api/v1/app/consultations/{c.Id}/messages/{m.Id}/media",
            mediaType = m.MediaContentType,
            mediaName = m.MediaName,
            createdAt = m.SentAt,
        };
    }

    private static object MapPayment(Payment p) => new
    {
        id = p.Id,
        consultationId = p.ConsultationId,
        consultationTitle = p.Consultation.Type == ConsultationType.Used
            ? $"تقييم {p.Consultation.Model}" : p.Consultation.Type == ConsultationType.General
                ? $"استشارة عامة: {p.Consultation.Topic ?? p.Consultation.Question}" : "ترشيح موبايل جديد",
        clientName = p.Consultation.Customer.FullName,
        expertName = p.Consultation.Expert?.NameAr ?? string.Empty,
        amount = p.Amount,
        currency = p.Currency,
        status = p.Status switch
        {
            PaymentStatus.Succeeded => "paid",
            PaymentStatus.Pending => "pending",
            PaymentStatus.Failed => "failed",
            PaymentStatus.RefundRequested => "refund_requested",
            PaymentStatus.Refunded => "refunded",
            _ => "pending",
        },
        providerReference = p.ProviderTransactionId ?? p.TransactionReference,
        createdAt = p.CreatedAt,
    };

    private async Task NotifyConsultationStatusAsync(Consultation consultation)
    {
        var update = new
        {
            consultationId = consultation.Id,
            status = MapConsultationStatus(consultation.Status, consultation.Expert is not null),
            paymentStatus = MapPaymentStatus(consultation.Payments.OrderByDescending(p => p.CreatedAt).FirstOrDefault()?.Status),
            lastActivityAt = consultation.UpdatedAt,
            acceptedAt = consultation.Status is ConsultationStatus.AwaitingCustomerApproval or ConsultationStatus.AwaitingPayment
                or ConsultationStatus.PaymentFailed or ConsultationStatus.InProgress
                or ConsultationStatus.AwaitingCustomerCompletion or ConsultationStatus.Completed
                    ? consultation.UpdatedAt : (DateTime?)null,
        };
        var participantIds = new[] { consultation.CustomerId, consultation.Expert?.UserId }
            .OfType<string>()
            .Distinct(StringComparer.Ordinal);
        foreach (var participantId in participantIds)
        {
            await chatHub.Clients.Group(ConsultationChatHub.GetUserGroupName(participantId))
                .SendAsync("ConsultationStatusChanged", update, HttpContext.RequestAborted);
        }
        await NotifyAdminsAsync("consultation_status_changed");
    }

    private Task NotifyAdminsAsync(string reason)
    {
        return chatHub.Clients.Group(ConsultationChatHub.AdminsGroupName)
            .SendAsync("AdminDashboardUpdated", new { reason, timestamp = DateTimeOffset.UtcNow }, HttpContext.RequestAborted);
    }

    private static string MapConsultationStatus(ConsultationStatus status, bool hasExpert) => status switch
    {
        ConsultationStatus.PendingExpertReview when hasExpert => "بانتظار رد الخبير",
        ConsultationStatus.PendingExpertReview => "بانتظار اختيار خبير",
        ConsultationStatus.AwaitingCustomerApproval or ConsultationStatus.AwaitingPayment
            or ConsultationStatus.PaymentFailed or ConsultationStatus.ReadyToStart => "بانتظار دفع العميل",
        ConsultationStatus.InProgress => "نشطة",
        ConsultationStatus.AwaitingCustomerCompletion => "بانتظار تأكيد العميل",
        ConsultationStatus.Completed => "مكتملة",
        ConsultationStatus.Rejected => "مرفوضة",
        ConsultationStatus.Cancelled => "ملغاة",
        _ => status.ToString(),
    };

    private static string MapPaymentStatus(PaymentStatus? status) => status switch
    {
        PaymentStatus.Succeeded => "paid",
        PaymentStatus.Pending => "pending",
        PaymentStatus.Failed => "failed",
        PaymentStatus.RefundRequested => "refund_requested",
        PaymentStatus.Refunded => "refunded",
        _ => "unpaid",
    };

    private async Task<object> GetRatingSummaryAsync(Guid consultationId)
    {
        var consultation = await dbContext.Consultations.Include(c => c.Expert)
            .Include(c => c.Expert).ThenInclude(e => e!.Reviews)
            .FirstAsync(c => c.Id == consultationId);
        return new
        {
            rating = consultation.Expert?.Rating ?? 0,
            reviews = consultation.Expert?.Reviews.Count(r => !r.IsHidden) ?? 0,
        };
    }

    private static bool TryParseAppStatus(string value, out ConsultationStatus status)
    {
        status = value switch
        {
            "بانتظار اختيار خبير" or "بانتظار رد الخبير" => ConsultationStatus.PendingExpertReview,
            "بانتظار دفع العميل" => ConsultationStatus.AwaitingPayment,
            "نشطة" => ConsultationStatus.InProgress,
            "بانتظار تأكيد العميل" => ConsultationStatus.AwaitingCustomerCompletion,
            "مكتملة" => ConsultationStatus.Completed,
            "ملغاة" => ConsultationStatus.Cancelled,
            _ => default,
        };
        return value is "بانتظار اختيار خبير" or "بانتظار رد الخبير" or "بانتظار دفع العميل"
            or "نشطة" or "بانتظار تأكيد العميل" or "مكتملة" or "ملغاة";
    }
}

public sealed class AppSendMessageDto
{
    public string? Text { get; set; }
    public IFormFile? Attachment { get; set; }
}
