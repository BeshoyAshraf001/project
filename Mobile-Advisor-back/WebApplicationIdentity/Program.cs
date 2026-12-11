using BLL;
using BLL.Services.MobileAdvisor;
using BLL.Services.MobileAdvisor.ConsultationService;
using DAL;
using DAL.Data;
using Scalar.AspNetCore;
using WebApplicationIdentity.Extensions.Jwt;
using WebApplicationIdentity.Extensions.Payments;
using WebApplicationIdentity.Hubs;
using WebApplicationIdentity.Infrastructure;

// Application composition root: load configuration, register services, then build the HTTP pipeline.
var builder = WebApplication.CreateBuilder(args);

// EventLog attempts to write privileged Windows event entries in development/test shells.
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// Register the API surface and shared infrastructure used by controllers and live chat.
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSignalR();

// DAL reads ConnectionStrings:cs from configuration, including ConnectionStrings__cs environment overrides.
builder.Services.AddDataAccess(builder.Configuration);
builder.Services.AddBusinessLogic();
builder.Services.AddSingleton<IConsultationAttachmentStorage, LocalConsultationAttachmentStorage>();
builder.Services.AddSingleton<IExpertCvStorage, LocalExpertCvStorage>();
builder.Services.Configure<BLL.DTOs.Payments.PaymobSettings>(
    builder.Configuration.GetSection(BLL.DTOs.Payments.PaymobSettings.SectionName)
);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddPaymobConfiguration(builder.Configuration);

// Browser access policy requested for the current integration setup; JWT authorization remains separate.
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:5173", "http://127.0.0.1:5173"];
        policy.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader().AllowCredentials();
    });
});

var app = builder.Build();

// Apply pending migrations and seed required data before accepting requests.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await DbInitializer.SeedAsync(services);
    }
    catch (Exception exception)
    {
        app.Logger.LogCritical(
            exception,
            "Database initialization failed. Verify SQL Server is running and the configured connection string is valid."
        );
        throw;
    }
}

// Convert unhandled exceptions into a consistent JSON 500 response.
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(
            new { status = 500, message = "An unexpected internal server error occurred." }
        );
    });
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
else
{
    app.UseHttpsRedirection();
}

// Middleware order matters: CORS must run before authentication and endpoint execution.
app.UseCors("FrontendCors");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ConsultationChatHub>("/hubs/consultation-chat");

app.Run();
