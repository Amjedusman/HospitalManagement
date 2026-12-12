using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Aggregates;
using HospitalManagement.Infrastructure.Persistence.Context;

namespace HospitalManagement.Infrastructure.Repositories.StaffMembers;

internal sealed class CreateStaffMemberRepository : ICreateStaffMemberRepository
{
    private readonly HospitalManagementDbContext _dbContext;

    public CreateStaffMemberRepository(
        HospitalManagementDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task AddAsync(
        StaffMember staffMember,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(staffMember);

        _dbContext.StaffMembers.Add(staffMember);

        return Task.CompletedTask;
    }
}