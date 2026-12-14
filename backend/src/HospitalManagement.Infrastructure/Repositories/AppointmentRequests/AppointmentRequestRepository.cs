using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.AppointmentRequests;

internal sealed class AppointmentRequestRepository(HospitalManagementDbContext dbContext)
    : IAppointmentRequestRepository
{
    public void Add(AppointmentRequest request) => dbContext.AppointmentRequests.Add(request);

    public async Task<IReadOnlyList<AppointmentRequest>> ListPendingProposalsAsync(Guid facilityId, CancellationToken cancellationToken)
    {
        var ids = await dbContext.Database.SqlQuery<Guid>($"""
            SELECT "Id" AS "Value" FROM "AppointmentRequests"
            WHERE "Status" = 'ProposalSent' AND "AnotherSlotRequestedAt" IS NULL
                AND "Proposal" IS NOT NULL AND ("Proposal"::jsonb ->> 'facilityId') = {facilityId.ToString("D")}
            """).ToArrayAsync(cancellationToken);
        return await dbContext.AppointmentRequests.AsNoTracking().Where(request => ids.Contains(request.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AppointmentRequest>> ListOwnedAsync(
        Guid patientId, CancellationToken cancellationToken) =>
        await dbContext.AppointmentRequests.AsNoTracking()
            .Where(request => request.PatientId == patientId)
            .OrderByDescending(request => request.UpdatedAt)
            .ThenByDescending(request => request.Id)
            .ToListAsync(cancellationToken);

    public Task<AppointmentRequest?> FindOwnedAsync(
        Guid patientId, Guid requestId, CancellationToken cancellationToken) =>
        dbContext.AppointmentRequests.AsNoTracking().SingleOrDefaultAsync(
            request => request.Id == requestId && request.PatientId == patientId, cancellationToken);

    public Task<uint?> FindOwnedVersionAsync(Guid patientId, Guid requestId, CancellationToken cancellationToken) =>
        dbContext.AppointmentRequests.Where(request => request.Id == requestId && request.PatientId == patientId)
            .Select(request => (uint?)EF.Property<uint>(request, "Version"))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<AppointmentRequest?> FindOwnedForUpdateAsync(
        Guid patientId, Guid requestId, CancellationToken cancellationToken)
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("The appointment request lock requires an active transaction.");
        }

        var lockKey = $"appointment-request:{requestId:D}";
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))", cancellationToken);

        var tracked = dbContext.AppointmentRequests.Local.FirstOrDefault(request => request.Id == requestId);
        if (tracked is not null)
        {
            await dbContext.Entry(tracked).ReloadAsync(cancellationToken);
            return dbContext.Entry(tracked).State != EntityState.Detached && tracked.PatientId == patientId ? tracked : null;
        }

        return await dbContext.AppointmentRequests.SingleOrDefaultAsync(
            request => request.Id == requestId && request.PatientId == patientId, cancellationToken);
    }
}
