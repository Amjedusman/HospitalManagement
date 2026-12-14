using HospitalManagement.Application.Features.Administrators.DTO.Requests;
using HospitalManagement.Application.Features.Administrators.DTO.Responses;
using HospitalManagement.Application.Features.Administrators.Interfaces;
using HospitalManagement.Application.Features.Scheduling.DTO.Responses;
using HospitalManagement.Application.Features.Scheduling.Interfaces;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;


namespace HospitalManagement.API.Controllers;

[ApiController]
[Route("api/administrators")]
public sealed class AdministratorsController : ControllerBase
{
    private readonly ICreateAdministratorService _createAdministratorService;
    private readonly IUserDirectoryService _userDirectory;
    private readonly IClinicianFacilityService _clinicianFacilities;

    public AdministratorsController(
        ICreateAdministratorService createAdministratorService, IUserDirectoryService userDirectory,
        IClinicianFacilityService clinicianFacilities)
    {
        _createAdministratorService = createAdministratorService;
        _userDirectory = userDirectory;
        _clinicianFacilities = clinicianFacilities;
    }

    [Authorize(Roles = "Administrator")]
    [HttpGet("facilities")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IReadOnlyList<FacilityOption>> ListFacilities(CancellationToken cancellationToken) =>
        _clinicianFacilities.ListAsync(cancellationToken);

    [Authorize(Roles = "Administrator")]
    [HttpGet("users")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<UserDirectoryPage> ListUsers([FromQuery] UserDirectoryQuery query, CancellationToken cancellationToken)
        => _userDirectory.ListAsync(query, cancellationToken);

    [Authorize(Roles = "Administrator")]
    [HttpGet("users/{userId}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<UserDirectoryDetails>> GetUser(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _userDirectory.FindAsync(userId, cancellationToken);
        return user is null ? Problem(statusCode: StatusCodes.Status404NotFound) : Ok(user);
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    [ProducesResponseType(typeof(RegisterAdministratorResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterAdministrator(
        [FromBody] RegisterAdministratorRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _createAdministratorService.RegisterAsync(
            request,
            cancellationToken);

        return Created(
            $"/api/administrators/{response.AdministratorId}",
            response);
    }

    
    [Authorize(Roles = "Administrator")]
    [HttpGet("admin-test")]
    public IActionResult AdminTest()
    {
        return Ok(new
        {
            Message = "Administrator authorization successful."
        });
    }
}
