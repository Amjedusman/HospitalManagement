using System.Security.Claims;
using HospitalManagement.Application.Features.Doctors.DTO.Requests;
using HospitalManagement.Application.Features.Doctors.DTO.Responses;
using HospitalManagement.Application.Features.Doctors.Interfaces;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace HospitalManagement.API.Controllers;

[ApiController]
[Route("api/doctors")]
public sealed class DoctorsController : ControllerBase
{
    private readonly ICreateDoctorService _createDoctorService;
    private readonly IDoctorAppointmentService _appointments;

    public DoctorsController(
        ICreateDoctorService createDoctorService,
        IDoctorAppointmentService appointments)
    {
        _createDoctorService = createDoctorService;
        _appointments = appointments;
    }

    [Authorize(Roles = "Doctor")]
    [HttpGet("me/appointments/upcoming")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> UpcomingAppointments(CancellationToken cancellationToken, [FromQuery] int page = 1)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId) || accountId == Guid.Empty)
            return Problem(statusCode: StatusCodes.Status401Unauthorized);

        var result = await _appointments.ListUpcomingAsync(accountId, page, cancellationToken);
        return result.Outcome switch
        {
            DoctorAppointmentOutcome.Success => Ok(result.Value),
            DoctorAppointmentOutcome.Forbidden => Problem(statusCode: StatusCodes.Status403Forbidden),
            DoctorAppointmentOutcome.NotFound => Problem(statusCode: StatusCodes.Status404NotFound),
            _ => throw new InvalidOperationException("Unexpected doctor appointment outcome.")
        };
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
