using HospitalManagement.Application.Features.Administrators.DTO.Requests;
using HospitalManagement.Application.Features.Administrators.DTO.Responses;
using HospitalManagement.Application.Features.Administrators.Interfaces;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;


namespace HospitalManagement.API.Controllers;

[ApiController]
[Route("api/administrators")]
public sealed class AdministratorsController : ControllerBase
{
    private readonly ICreateAdministratorService _createAdministratorService;

    public AdministratorsController(
        ICreateAdministratorService createAdministratorService)
    {
        _createAdministratorService = createAdministratorService;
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