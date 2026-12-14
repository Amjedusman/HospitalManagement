using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Administrators.DTO.Responses;
using HospitalManagement.Domain.UserAccounts.Aggregates;
using HospitalManagement.Domain.UserAccounts.Enums;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.Administrators;

internal sealed class UserDirectoryRepository(HospitalManagementDbContext db) : IUserDirectoryRepository
{
    private const int PageSize = 25;

    public async Task<UserDirectoryPage> ListAsync(UserRole? role, string search, int page, CancellationToken ct)
    {
        var accounts = db.UserAccounts.AsNoTracking();
        var counts = await accounts.GroupBy(account => account.Role)
            .Select(group => new { Role = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Role, group => group.Count, ct);
        if (role.HasValue) accounts = accounts.Where(account => account.Role == role.Value);

        var query = Profiles(accounts);
        if (search.Length > 0)
        {
            var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(row => EF.Functions.ILike(row.Email, pattern, "\\") ||
                EF.Functions.ILike((row.FirstName ?? "") + " " + (row.LastName ?? ""), pattern, "\\"));
        }

        var rows = await query.OrderBy(row => row.LastName).ThenBy(row => row.FirstName)
            .ThenBy(row => row.Email).ThenBy(row => row.UserId)
            .Skip((page - 1) * PageSize).Take(PageSize + 1).ToListAsync(ct);

        return new(rows.Take(PageSize).ToArray(), page, rows.Count > PageSize, new(
            counts.GetValueOrDefault(UserRole.Patient), counts.GetValueOrDefault(UserRole.Doctor),
            counts.GetValueOrDefault(UserRole.Nurse), counts.GetValueOrDefault(UserRole.StaffMember),
            counts.GetValueOrDefault(UserRole.Administrator)));
    }

    public async Task<UserDirectoryDetails?> FindAsync(Guid userId, CancellationToken ct)
    {
        var user = await Profiles(db.UserAccounts.AsNoTracking().Where(account => account.Id == userId))
            .SingleOrDefaultAsync(ct);
        if (user is null) return null;

        if (user.Role == UserRole.Patient && user.ProfileId is { } profileId)
        {
            var patient = await db.Patients.AsNoTracking().Where(p => p.Id == profileId)
                .Select(p => new { p.Demographics.DateOfBirth, Phone = p.ContactInformation.PhoneNumber.Value })
                .SingleOrDefaultAsync(ct);
            return new(user, patient?.DateOfBirth, patient?.Phone);
        }

        return new(user, null, null);
    }

    private IQueryable<UserDirectoryItem> Profiles(IQueryable<UserAccount> accounts) =>
        from account in accounts
        from patient in db.Patients.Where(p => account.Role == UserRole.Patient && p.UserAccountId == account.Id)
            .OrderBy(p => p.Id).Take(1).DefaultIfEmpty()
        from doctor in db.Doctors.Where(p => account.Role == UserRole.Doctor && p.UserAccountId == account.Id)
            .OrderBy(p => p.Id).Take(1).DefaultIfEmpty()
        from nurse in db.Nurses.Where(p => account.Role == UserRole.Nurse && p.UserAccountId == account.Id)
            .OrderBy(p => p.Id).Take(1).DefaultIfEmpty()
        from staff in db.StaffMembers.Where(p => account.Role == UserRole.StaffMember && p.UserAccountId == account.Id)
            .OrderBy(p => p.Id).Take(1).DefaultIfEmpty()
        from admin in db.Administrators.Where(p => account.Role == UserRole.Administrator && p.UserAccountId == account.Id)
            .OrderBy(p => p.Id).Take(1).DefaultIfEmpty()
        select new UserDirectoryItem
        {
            UserId = account.Id,
            Email = account.Email.Value,
            Role = account.Role,
            CreatedAt = account.CreatedAt,
            ProfileId = (Guid?)patient!.Id ?? (Guid?)doctor!.Id ?? (Guid?)nurse!.Id ?? (Guid?)staff!.Id ?? (Guid?)admin!.Id,
            FirstName = patient!.Demographics.FirstName ?? doctor!.FirstName ?? nurse!.FirstName ?? staff!.FirstName ?? admin!.FirstName,
            LastName = patient!.Demographics.LastName ?? doctor!.LastName ?? nurse!.LastName ?? staff!.LastName ?? admin!.LastName,
            Department = doctor!.Department,
            StaffRole = staff == null ? null : staff.StaffRole.ToString()
        };
}
