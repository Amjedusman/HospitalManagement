using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.AppointmentRequests;

internal sealed class AppointmentRequestRepository(HospitalManagementDbContext dbContext)
    : IAppointmentRequestRepository
{
    public void Add(AppointmentRequest request) => dbContext.AppointmentRequests.Add(request);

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

        return await dbContext.AppointmentRequests.SingleOrDefaultAsync(
            request => request.Id == requestId && request.PatientId == patientId, cancellationToken);
    }
}
