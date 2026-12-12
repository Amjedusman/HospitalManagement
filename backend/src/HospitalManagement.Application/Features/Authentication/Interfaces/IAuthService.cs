using HospitalManagement.Application.Features.Authentication.DTOs.Requests;
using HospitalManagement.Application.Features.Authentication.DTOs.Responses;

namespace HospitalManagement.Application.Features.Authentication.Interfaces;

public interface IAuthService
{
    Task<AuthenticationResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    Task<AuthenticationResult> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);

    Task LogoutAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);
}