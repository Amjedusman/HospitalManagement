using HospitalManagement.Application.Features.StaffMembers.DTO.Requests;
using HospitalManagement.Application.Features.StaffMembers.DTO.Responses;
using HospitalManagement.Application.Features.StaffMembers.Interfaces;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace HospitalManagement.API.Controllers;

[ApiController]
[Route("api/staff-members")]
public sealed class StaffMembersController : ControllerBase
{
    private readonly ICreateStaffMemberService _createStaffMemberService;

    public StaffMembersController(
        ICreateStaffMemberService createStaffMemberService)
    {
        _createStaffMemberService = createStaffMemberService;
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    [ProducesResponseType(
        typeof(RegisterStaffMemberResponse),
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterStaffMember(
        [FromBody] RegisterStaffMemberRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _createStaffMemberService.RegisterAsync(
            request,
            cancellationToken);

        return Created(
            $"/api/staff-members/{response.StaffMemberId}",
            response);
    }
}