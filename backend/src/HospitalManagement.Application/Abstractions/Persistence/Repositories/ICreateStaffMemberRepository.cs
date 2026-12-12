using HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Aggregates;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface ICreateStaffMemberRepository
{
    Task AddAsync(
        StaffMember staffMember,
        CancellationToken cancellationToken = default);
}