using System.Data;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.Enums;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.Scheduling.Availability.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace HospitalManagement.Infrastructure.Persistence.Context;

public sealed partial class HospitalManagementDbContext
{
    private GuardedSchedulingWrite? _schedulingWrite;
    private bool _schedulingScopeRetired;
    internal bool HasGuardedSchedulingWrite => _schedulingWrite is not null;

    internal void EnsureSchedulingScopeCanWrite()
    {
        if (_schedulingScopeRetired)
        {
            throw new InvalidOperationException("A failed scheduling write requires a fresh dependency injection scope.");
        }
    }

    internal void BeginGuardedSchedulingWrite(SchedulingResources resources, AppointmentSchedule interval)
    {
        EnsureSchedulingScopeCanWrite();
        var transaction = Database.CurrentTransaction;
        if (transaction is null || transaction.GetDbTransaction().IsolationLevel != IsolationLevel.ReadCommitted)
        {
            throw new InvalidOperationException("Scheduling requires an active read-committed Unit of Work transaction.");
        }

        if (_schedulingWrite is not null || ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException("Use a dedicated write scope and stage scheduling before staging related workflow changes.");
        }

        _schedulingWrite = new GuardedSchedulingWrite(transaction.TransactionId, resources, interval);
    }

    internal void MarkSchedulingLocksAcquired()
    {
        RequireSchedulingTransaction().LocksAcquired = true;
    }

    internal void StageSchedulingAppointment(Appointment appointment)
    {
        var write = RequireSchedulingTransaction();
        if (!write.LocksAcquired || write.Appointment is not null ||
            SchedulingResources.From(appointment) != write.Resources || appointment.Schedule != write.Schedule ||
            Entry(appointment).State != EntityState.Detached)
        {
            throw new InvalidOperationException("Only the validated new appointment may be staged in the scheduling transaction.");
        }

        write.Appointment = appointment;
        Appointments.Add(appointment);
    }

    internal void BindBookedAvailability(IReadOnlyList<Availability> rows, Guid appointmentId)
    {
        var write = RequireSchedulingTransaction();
        if (write.Appointment?.Id != appointmentId || write.BookedAvailability.Count != 0 ||
            rows.Any(row => row.Status != AvailabilityStatus.Booked || row.BookedAppointmentId != appointmentId))
            throw new InvalidOperationException("Availability booking must belong to the staged appointment.");

        write.BookedAvailability = rows.Select(row => new GuardedAvailability(
            row, row.ResourceType, row.ResourceId, row.FacilityId, row.Start, row.End)).ToArray();
    }

    internal void ValidateSchedulingCommit()
    {
        var write = RequireSchedulingTransaction();
        ValidateStagedAppointment(write);
        if (!write.AppointmentSaved || write.Appointment is null ||
            Entry(write.Appointment).State != EntityState.Unchanged || ChangeTracker.HasChanges() ||
            write.BookedAvailability.Any(row => Entry(row.Entity).State != EntityState.Unchanged))
        {
            throw new InvalidOperationException("Save the validated appointment and related changes before committing.");
        }
    }

    internal void CompleteGuardedSchedulingWrite() => _schedulingWrite = null;

    internal void RetireSchedulingScope()
    {
        _schedulingScopeRetired = true;
        ChangeTracker.Clear();
        // Keep the transaction binding until Unit of Work processes rollback.
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        try
        {
            var stagedInsert = ValidateSchedulingSave();
            var saved = base.SaveChanges(acceptAllChangesOnSuccess);
            if (stagedInsert is not null)
            {
                stagedInsert.AppointmentSaved = saved > 0;
            }

            return saved;
        }
        catch
        {
            if (HasGuardedSchedulingWrite)
            {
                RetireSchedulingScope();
            }

            throw;
        }
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        try
        {
            var stagedInsert = ValidateSchedulingSave();
            var saved = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            if (stagedInsert is not null)
            {
                stagedInsert.AppointmentSaved = saved > 0;
            }

            return saved;
        }
        catch
        {
            if (HasGuardedSchedulingWrite)
            {
                RetireSchedulingScope();
            }

            throw;
        }
    }

    private GuardedSchedulingWrite RequireSchedulingTransaction()
    {
        EnsureSchedulingScopeCanWrite();
        var write = _schedulingWrite;
        if (write is null || Database.CurrentTransaction?.TransactionId != write.TransactionId)
        {
            throw new InvalidOperationException("The scheduling write is bound to its original transaction.");
        }

        return write;
    }

    private GuardedSchedulingWrite? ValidateSchedulingSave()
    {
        EnsureSchedulingScopeCanWrite();
        var added = ChangeTracker.Entries<Appointment>().Where(entry => entry.State == EntityState.Added);
        if (_schedulingWrite is null)
        {
            if (added.Any())
            {
                throw new InvalidOperationException("Stage new appointments through the scheduling service.");
            }

            return null;
        }

        var write = RequireSchedulingTransaction();
        ValidateStagedAppointment(write);
        if (write.Appointment is null || added.Any(entry => !ReferenceEquals(entry.Entity, write.Appointment)))
        {
            throw new InvalidOperationException("Only the staged appointment may be saved by this scheduling transaction.");
        }

        var isInsert = Entry(write.Appointment).State == EntityState.Added;
        if (!isInsert && !write.AppointmentSaved)
        {
            throw new InvalidOperationException("The staged appointment must be saved as a new appointment.");
        }

        return isInsert ? write : null;
    }

    private void ValidateStagedAppointment(GuardedSchedulingWrite write)
    {
        if (write.BookedAvailability.Any(row =>
            Entry(row.Entity).State is EntityState.Detached or EntityState.Deleted ||
            row.Entity.ResourceType != row.Type || row.Entity.ResourceId != row.ResourceId ||
            row.Entity.FacilityId != row.FacilityId || row.Entity.Start != row.Start || row.Entity.End != row.End ||
            row.Entity.Status != AvailabilityStatus.Booked || row.Entity.BookedAppointmentId != write.Appointment?.Id))
            throw new InvalidOperationException("Protected availability changed after scheduling validation.");

        if (write.Appointment is { } appointment &&
            (SchedulingResources.From(appointment) != write.Resources || appointment.Schedule != write.Schedule ||
             appointment.Status is not (AppointmentStatus.Scheduled or AppointmentStatus.Confirmed) ||
             Entry(appointment).State is EntityState.Detached or EntityState.Deleted))
        {
            throw new InvalidOperationException("The appointment occupancy changed after scheduling validation.");
        }
    }

    private sealed record GuardedAvailability(Availability Entity, AvailabilityResourceType Type, Guid ResourceId,
        Guid? FacilityId, DateTimeOffset Start, DateTimeOffset End);

    private sealed class GuardedSchedulingWrite(Guid transactionId, SchedulingResources resources, AppointmentSchedule schedule)
    {
        public IReadOnlyList<GuardedAvailability> BookedAvailability { get; set; } = [];
        public Guid TransactionId { get; } = transactionId;
        public SchedulingResources Resources { get; } = resources;
        public bool LocksAcquired { get; set; }
        public Appointment? Appointment { get; set; }
        public AppointmentSchedule Schedule { get; } = schedule;
        public bool AppointmentSaved { get; set; }
    }
}
