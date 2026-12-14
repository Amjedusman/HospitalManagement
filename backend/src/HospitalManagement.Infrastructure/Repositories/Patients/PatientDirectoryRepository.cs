using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Patients.DTO.Responses;
using HospitalManagement.Domain.UserAccounts.Enums;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.Patients;

internal sealed class PatientDirectoryRepository(HospitalManagementDbContext db) : IPatientDirectoryRepository
{
    private const int PageSize = 25;

    public async Task<PatientDirectoryPage> ListAsync(string search, int page, CancellationToken ct)
    {
        var query =
            from account in db.UserAccounts.AsNoTracking()
            where account.Role == UserRole.Patient
            from patient in db.Patients.Where(p => p.UserAccountId == account.Id).OrderBy(p => p.Id).Take(1)
            select new
            {
                PatientId = patient.Id, patient.Demographics.FirstName, patient.Demographics.LastName,
                Email = account.Email.Value, patient.RegisteredAt
            };

        var total = await query.CountAsync(ct);
        if (search.Length > 0)
        {
            var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(row => EF.Functions.ILike(row.Email, pattern, "\\") ||
                EF.Functions.ILike(row.FirstName + " " + row.LastName, pattern, "\\"));
        }

        var rows = await query.OrderBy(row => row.LastName).ThenBy(row => row.FirstName).ThenBy(row => row.PatientId)
            .Skip((page - 1) * PageSize).Take(PageSize + 1)
            .Select(row => new PatientDirectoryItem(row.PatientId, row.FirstName, row.LastName, row.Email, row.RegisteredAt))
            .ToListAsync(ct);
        return new(rows.Take(PageSize).ToArray(), page, rows.Count > PageSize, total);
    }
}
