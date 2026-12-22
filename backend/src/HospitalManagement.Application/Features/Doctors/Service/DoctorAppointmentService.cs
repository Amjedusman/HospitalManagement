using System.ComponentModel.DataAnnotations;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Doctors.DTO.Responses;
using HospitalManagement.Application.Features.Doctors.Interfaces;
using HospitalManagement.Domain.UserAccounts.Enums;

namespace HospitalManagement.Application.Features.Doctors.Services;

internal sealed class DoctorAppointmentService(
    IAuthRepository accounts, IDoctorAppointmentRepository appointments, TimeProvider clock) : IDoctorAppointmentService
{
    private const int PageSize = 25;

    public async Task<DoctorAppointmentResult> ListUpcomingAsync(
        Guid accountId, int page, CancellationToken cancellationToken)
    {
        var account = await accounts.GetByIdAsync(accountId, cancellationToken);
        if (account is not { IsActive: true, Role: UserRole.Doctor })
            return new(DoctorAppointmentOutcome.Forbidden);

        if (page < 1 || page > int.MaxValue / PageSize)
            throw new ValidationException("Select a valid page number.");

        var doctorId = await appointments.FindDoctorIdAsync(accountId, cancellationToken);
        if (doctorId is null)
            return new(DoctorAppointmentOutcome.NotFound);

        var rows = await appointments.ListUpcomingAsync(
            doctorId.Value, clock.GetUtcNow(), (page - 1) * PageSize, PageSize + 1, cancellationToken);
        return new(DoctorAppointmentOutcome.Success, new(rows.Take(PageSize).ToArray(), page, rows.Count > PageSize));
    }
}
