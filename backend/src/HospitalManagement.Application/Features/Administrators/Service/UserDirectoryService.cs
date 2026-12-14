using System.ComponentModel.DataAnnotations;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Administrators.DTO.Requests;
using HospitalManagement.Application.Features.Administrators.DTO.Responses;
using HospitalManagement.Application.Features.Administrators.Interfaces;
using HospitalManagement.Domain.UserAccounts.Enums;

namespace HospitalManagement.Application.Features.Administrators.Services;

internal sealed class UserDirectoryService(IUserDirectoryRepository repository) : IUserDirectoryService
{
    internal const int PageSize = 25;

    public Task<UserDirectoryPage> ListAsync(UserDirectoryQuery query, CancellationToken cancellationToken)
    {
        var search = query.Search?.Trim() ?? string.Empty;
        if (search.Length > 100) throw new ValidationException("Search must be 100 characters or fewer.");
        if (query.Page < 1 || query.Page > int.MaxValue / PageSize)
            throw new ValidationException("Select a valid page number.");

        UserRole? role = null;
        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var roleName = query.Role.Trim();
            if (!Enum.GetNames<UserRole>().Contains(roleName, StringComparer.OrdinalIgnoreCase))
                throw new ValidationException("Select a valid user role.");
            role = Enum.Parse<UserRole>(roleName, ignoreCase: true);
        }

        return repository.ListAsync(role, search, query.Page, cancellationToken);
    }

    public Task<UserDirectoryDetails?> FindAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty) throw new ValidationException("Provide a valid account ID.");
        return repository.FindAsync(userId, cancellationToken);
    }
}
