using HospitalManagement.Application.Features.Nurses.DTO.Requests;
using HospitalManagement.Application.Features.Nurses.DTO.Responses;
using HospitalManagement.Application.Features.Nurses.Interfaces;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace HospitalManagement.API.Controllers;

[ApiController]
[Route("api/nurses")]
public sealed class NursesController : ControllerBase
{
    private readonly ICreateNurseService _createNurseService;

    public NursesController(
        ICreateNurseService createNurseService)
    {
        _createNurseService = createNurseService;
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    [ProducesResponseType(typeof(RegisterNurseResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterNurse(
        [FromBody] RegisterNurseRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _createNurseService.RegisterAsync(
            request,
            cancellationToken);

        return Created(
            $"/api/nurses/{response.NurseId}",
            response);
    }
}