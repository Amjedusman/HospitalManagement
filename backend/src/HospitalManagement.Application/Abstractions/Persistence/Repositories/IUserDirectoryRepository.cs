using HospitalManagement.Application.Features.Administrators.DTO.Responses;
using HospitalManagement.Domain.UserAccounts.Enums;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface IUserDirectoryRepository
{
    Task<UserDirectoryPage> ListAsync(UserRole? role, string search, int page, CancellationToken cancellationToken);
    Task<UserDirectoryDetails?> FindAsync(Guid userId, CancellationToken cancellationToken);
}
