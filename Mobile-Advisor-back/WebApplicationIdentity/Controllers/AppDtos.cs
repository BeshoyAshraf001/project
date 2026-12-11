using Microsoft.AspNetCore.Http;

namespace WebApplicationIdentity.Controllers;

public sealed class AppRegisterDto
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = "client";
}

public sealed class AppPasswordResetRequestDto
{
    public string Phone { get; set; } = string.Empty;
}

public sealed class AppGoogleLoginDto
{
    public string Credential { get; set; } = string.Empty;
}

public sealed class AppPasswordResetConfirmDto
{
    public string Phone { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public sealed class AppConsultationRequestDto
{
    public string Type { get; set; } = "new";
    public string? Title { get; set; }
    public decimal? Budget { get; set; }
    public string? Usage { get; set; }
    public string? Model { get; set; }
    public decimal? AskingPrice { get; set; }
    public string? Condition { get; set; }
    public string? Topic { get; set; }
    public string? Details { get; set; }
    public List<IFormFile> Photos { get; set; } = [];
}

public sealed class AppConsultationUpdateDto
{
    public string? Status { get; set; }
    public string? ExpertId { get; set; }
    public string? ExpertEmail { get; set; }
    public decimal? ExpertPrice { get; set; }
    public string? CompletionReason { get; set; }
    public DateTime? PaymentExpiresAt { get; set; }
}

public sealed class AppExpertApplicationDto
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string Capabilities { get; set; } = string.Empty;
    public string QuestionAnswer { get; set; } = string.Empty;
    public int YearsExperience { get; set; }
    public IFormFile Cv { get; set; } = null!;
    public IFormFile? Proof { get; set; }
}

public sealed class AppApplicationReviewDto
{
    public string Status { get; set; } = string.Empty;
    public string? Reason { get; set; }
}

public sealed class AppExpertCreateDto
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string? Capabilities { get; set; }
    public decimal Price { get; set; }
}

public sealed class AppExpertUpdateDto
{
    public string? Specialty { get; set; }
    public string? Capabilities { get; set; }
    public decimal? Price { get; set; }
    public bool? Active { get; set; }
    public bool? RequiresPricing { get; set; }
}

public sealed class AppUserUpdateDto
{
    public bool? Active { get; set; }
}

public sealed class AppRatingDto
{
    public int Rating { get; set; }
    public string ConsultationId { get; set; } = string.Empty;
}

