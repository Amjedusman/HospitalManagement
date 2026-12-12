
using System.Security.Claims;
using System.Text;

using HospitalManagement.API.Errors;
using HospitalManagement.API.Scheduling;
using HospitalManagement.Application;
using HospitalManagement.Application.Features.AppointmentRequests;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Infrastructure;
using HospitalManagement.Infrastructure.Authentication;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.DependencyInjection;

using Scalar.AspNetCore;

if (args.Length > 0 && args[0] == "scheduling")
{
    Environment.ExitCode = await SchedulingImport.RunAsync(args);
    return;
}

var builder = WebApplication.CreateBuilder(args);

// Register controllers
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// --------------------------------------------------
// JWT configuration
// --------------------------------------------------

var jwtSettings = builder.Configuration
    .GetSection(JwtSettings.SectionName)
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        "JWT configuration is missing.");

if (string.IsNullOrWhiteSpace(jwtSettings.Issuer))
{
    throw new InvalidOperationException(
        "JWT Issuer is not configured.");
}

if (string.IsNullOrWhiteSpace(jwtSettings.Audience))
{
    throw new InvalidOperationException(
        "JWT Audience is not configured.");
}

if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey))
{
    throw new InvalidOperationException(
        "JWT SecretKey is not configured.");
}

var signingKeyBytes = Encoding.UTF8.GetBytes(jwtSettings.SecretKey);

if (signingKeyBytes.Length < 32)
{
    throw new InvalidOperationException(
        "JWT SecretKey must contain at least 32 bytes.");
}

if (jwtSettings.AccessTokenExpirationMinutes <= 0)
{
    throw new InvalidOperationException(
        "JWT access token expiration must be greater than zero.");
}

if (jwtSettings.RefreshTokenExpirationDays <= 0)
{
    throw new InvalidOperationException(
        "JWT refresh token expiration must be greater than zero.");
}

// Authentication: validate incoming JWT access tokens.
// --------------------------------------------------
// Authentication
// --------------------------------------------------

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = true;
    // The generator includes the session ID and the full identity claim names.
    options.MapInboundClaims = false;

    options.TokenValidationParameters =
        new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,

            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                signingKeyBytes),

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,

            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.NameIdentifier
        };

    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            // 1. Read the session ID from the JWT.
            var sessionIdClaim = context.Principal?
                .FindFirst("sid")?.Value;

            if (!Guid.TryParse(sessionIdClaim, out var sessionId) ||
                sessionId == Guid.Empty)
            {
                context.Fail("Invalid or missing session ID.");
                return;
            }

            // 2. Resolve the repository from the current request scope.
            var refreshTokenRepository = context.HttpContext
                .RequestServices
                .GetRequiredService<IRefreshTokenRepository>();

            // 3. Check whether this session still has an active token.
            var isSessionActive =
                await refreshTokenRepository.HasActiveTokenInFamilyAsync(
                    sessionId,
                    DateTimeOffset.UtcNow,
                    context.HttpContext.RequestAborted);

            // 4. Reject access tokens belonging to revoked sessions.
            if (!isSessionActive)
            {
                context.Fail("This login session has been revoked.");
            }
        }
    };
});


// --------------------------------------------------
// Authorization
// --------------------------------------------------

builder.Services.AddAuthorization();

// --------------------------------------------------
// Application Layer
// --------------------------------------------------

builder.Services.AddSingleton(new AppointmentRequestOptions(
    Guid.TryParse(builder.Configuration["AppointmentRequests:PortalSettingsId"], out var portalSettingsId) &&
    portalSettingsId != Guid.Empty ? portalSettingsId : null));
builder.Services.AddSingleton(
    builder.Configuration.GetSection("AppointmentProposals").Get<AppointmentProposalOptions>() ?? new());
builder.Services.AddApplication();
builder.Services.AddScoped<HospitalManagement.API.Triage.TriageDispatch>();
var triageSection = builder.Configuration.GetSection("Triage");
var triageOptions = new HospitalManagement.Application.Features.Triage.TriageOptions();
if (bool.TryParse(triageSection["Enabled"], out var triageEnabled) && triageEnabled)
{
    try
    {
        triageOptions = triageSection.Get<HospitalManagement.Application.Features.Triage.TriageOptions>() ?? triageOptions;
        triageOptions.Enabled = !triageOptions.SyntheticFixture || builder.Environment.IsDevelopment();
    }
    catch (InvalidOperationException)
    {
        // Leave the clinical settings empty so processing reports a configuration block.
        triageOptions.Enabled = true;
    }
}
builder.Services.AddSingleton(triageOptions);

// --------------------------------------------------
// Infrastructure Layer
// --------------------------------------------------

builder.Services.AddInfrastructure(builder.Configuration);

// --------------------------------------------------
// CORS
// --------------------------------------------------

var frontendOrigins = builder.Configuration
    .GetSection("Frontend:AllowedOrigins")
    .Get<string[]>() ?? [];

if (frontendOrigins.Length == 0 && builder.Environment.IsDevelopment())
{
    frontendOrigins = ["http://localhost:5173"];
}

if (frontendOrigins.Length == 0)
{
    throw new InvalidOperationException(
        "At least one Frontend:AllowedOrigins entry must be configured.");
}

if (frontendOrigins.Any(origin =>
        !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
        uri.Scheme is not ("http" or "https") ||
        uri.UserInfo.Length != 0 ||
        !string.Equals(origin, uri.GetLeftPart(UriPartial.Authority),
            StringComparison.OrdinalIgnoreCase)))
{
    throw new InvalidOperationException(
        "Frontend:AllowedOrigins must contain HTTP or HTTPS origins without paths or trailing slashes.");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy
            .WithOrigins(frontendOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(context => Results
    .Problem(statusCode: context.HttpContext.Response.StatusCode)
    .ExecuteAsync(context.HttpContext));

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // OpenAPI JSON
    app.MapOpenApi();

    // Scalar API Reference
    app.MapScalarApiReference("/scalar");

    // Swagger UI
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/openapi/v1.json",
            "Hospital Management API v1");

        options.RoutePrefix = "swagger";
    });
}

// HTTPS
app.UseHttpsRedirection();

// CORS
app.UseCors("FrontendPolicy");

// Authentication
app.UseAuthentication();

// Authorization
app.UseAuthorization();

// Map Controllers
app.MapControllers();

app.Run();
