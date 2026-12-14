using HospitalManagement.Application.Features.Administrators.DTO.Requests;
using HospitalManagement.Application.Features.Administrators.DTO.Responses;

namespace HospitalManagement.Application.Features.Administrators.Interfaces;

public interface IUserDirectoryService
{
    Task<UserDirectoryPage> ListAsync(UserDirectoryQuery query, CancellationToken cancellationToken);
    Task<UserDirectoryDetails?> FindAsync(Guid userId, CancellationToken cancellationToken);
}
