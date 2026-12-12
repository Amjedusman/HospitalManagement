
using HospitalManagement.Application.Features.Authentication.DTOs.Requests;
using HospitalManagement.Application.Features.Authentication.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace HospitalManagement.API.Controllers;


[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    
    private const string RefreshCookieName = "__Secure-HM.RefreshToken";

    private readonly IAuthService _authService;
    private readonly CorsPolicy _frontendPolicy;

    public AuthController(
        IAuthService authService,
        IOptions<CorsOptions> corsOptions)
    {
        _authService = authService;
        _frontendPolicy = corsOptions.Value.GetPolicy("FrontendPolicy")
            ?? throw new InvalidOperationException("The frontend CORS policy is missing.");
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return Problem(statusCode: StatusCodes.Status403Forbidden);
        }

        try
        {
            var result = await _authService.LoginAsync(
                request,
                cancellationToken);

            SetRefreshTokenCookie(
                result.RefreshToken,
                result.RefreshTokenExpiresAt);

            return Ok(result.Response);
        }
        catch (UnauthorizedAccessException)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized,
                detail: "Invalid email or password.");
        }
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(
        CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return Problem(statusCode: StatusCodes.Status403Forbidden);
        }

        var refreshToken = Request.Cookies[RefreshCookieName];

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            ClearRefreshTokenCookie();

            return Problem(statusCode: StatusCodes.Status401Unauthorized,
                detail: "Refresh token is missing. Please log in again.");
        }

        try
        {
            var result = await _authService.RefreshAsync(
                refreshToken,
                cancellationToken);

            SetRefreshTokenCookie(
                result.RefreshToken,
                result.RefreshTokenExpiresAt);

            return Ok(result.Response);
        }
        catch (UnauthorizedAccessException)
        {
            ClearRefreshTokenCookie();

            return Problem(statusCode: StatusCodes.Status401Unauthorized,
                detail: "Invalid or expired refresh token. Please log in again.");
        }
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return Problem(statusCode: StatusCodes.Status403Forbidden);
        }

        var refreshToken = Request.Cookies[RefreshCookieName];

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            await _authService.LogoutAsync(refreshToken, cancellationToken);
        }

        ClearRefreshTokenCookie();
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult GetCurrentUser()
    {
        return Ok(new
        {
            UserId = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,

            Email = User.FindFirst(
                System.Security.Claims.ClaimTypes.Email)?.Value,

            Role = User.FindFirst(
                System.Security.Claims.ClaimTypes.Role)?.Value
        });
    }

    private bool HasTrustedOrigin()
    {
        var origin = Request.Headers["Origin"].ToString();

        if (string.IsNullOrWhiteSpace(origin))
        {
            return false;
        }

        return _frontendPolicy.IsOriginAllowed(origin);
    }

    private void SetRefreshTokenCookie(
        string refreshToken,
        DateTimeOffset expiresAt)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/api/auth",
            Expires = expiresAt,
            IsEssential = true
        };

        Response.Cookies.Append(
            RefreshCookieName,
            refreshToken,
            cookieOptions);
    }

    private void ClearRefreshTokenCookie()
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/api/auth",
            Expires = DateTimeOffset.UnixEpoch,
            IsEssential = true
        };

        Response.Cookies.Delete(
            RefreshCookieName,
            cookieOptions);
    }
}
