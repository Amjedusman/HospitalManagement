using HospitalManagement.Application.Features.Doctors.DTO.Requests;
using HospitalManagement.Application.Features.Doctors.Interfaces;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace HospitalManagement.API.Controllers;

[ApiController]
[Route("api/doctors")]
public sealed class DoctorsController : ControllerBase
{
    private readonly ICreateDoctorService _createDoctorService;

    public DoctorsController(
        ICreateDoctorService createDoctorService)
    {
        _createDoctorService = createDoctorService;
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterDoctorRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _createDoctorService.RegisterAsync(
            request,
            cancellationToken);

        return Created(
            $"/api/doctors/{response.DoctorId}",
            response);
    }
}