namespace HospitalManagement.Application.Features.Authentication.DTOs.Responses;

public sealed record AuthenticationResult(
    LoginResponse Response,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);