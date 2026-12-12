using HospitalManagement.Application.Features.StaffMembers.DTO.Requests;
using HospitalManagement.Application.Features.StaffMembers.DTO.Responses;

namespace HospitalManagement.Application.Features.StaffMembers.Interfaces;

public interface ICreateStaffMemberService
{
    Task<RegisterStaffMemberResponse> RegisterAsync(
        RegisterStaffMemberRequest request,
        CancellationToken cancellationToken = default);
}