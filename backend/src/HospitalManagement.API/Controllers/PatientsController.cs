using System.Security.Claims;
using HospitalManagement.Application.Features.Patients.DTO.Requests;
using HospitalManagement.Application.Features.Patients.DTO.Responses;
using HospitalManagement.Application.Features.Patients.Interfaces;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace HospitalManagement.API.Controllers;

[ApiController]
[Route("api/patients")]
public sealed class PatientsController : ControllerBase
{
    private readonly ICreatePatientService _createPatientService;
    private readonly IPatientProfileService _patientProfileService;
    private readonly IPatientDirectoryService _patientDirectory;

    public PatientsController(
        ICreatePatientService patientService,
        IPatientProfileService patientProfileService,
        IPatientDirectoryService patientDirectory)
    {
        _createPatientService = patientService;
        _patientProfileService = patientProfileService;
        _patientDirectory = patientDirectory;
    }

    [Authorize(Roles = "Administrator,StaffMember")]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<PatientDirectoryPage> ListPatients(
        CancellationToken cancellationToken, [FromQuery] string? search = null, [FromQuery] int page = 1)
        => _patientDirectory.ListAsync(search, page, cancellationToken);

    [Authorize(Roles = "Administrator,StaffMember")]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterPatientRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _createPatientService.RegisterAsync(
            request,
            cancellationToken);

        return Created(
            $"/api/patients/{response.PatientId}",
            response);
    }

    [Authorize(Roles = "Patient")]
    [HttpGet("me")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<PatientProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyProfile(CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        return ProfileResult(await _patientProfileService.GetAsync(accountId, cancellationToken));
    }

    [Authorize(Roles = "Patient")]
    [HttpPut("me")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<PatientProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMyProfile(
        [FromBody] UpdatePatientProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        return ProfileResult(await _patientProfileService.UpdateAsync(accountId, request, cancellationToken));
    }

    private bool TryGetAccountId(out Guid accountId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out accountId) && accountId != Guid.Empty;

    private IActionResult ProfileResult(PatientProfileResponse? profile) =>
        profile is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, detail: "This account has no patient profile.")
            : Ok(profile);
}
