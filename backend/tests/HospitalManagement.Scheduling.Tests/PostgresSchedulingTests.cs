using System.Globalization;
using HospitalManagement.Application;
using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Features.AppointmentRequests;
using HospitalManagement.Application.Features.Scheduling;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Scheduling.DTO.Responses;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Aggregates;
using HospitalManagement.Domain.Patients.Aggregates;
using HospitalManagement.Domain.Patients.ValueObjects;
using HospitalManagement.Domain.PortalConfiguration.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Scheduling.Facilities.Aggregates;
using HospitalManagement.Domain.Scheduling.Facilities.ValueObjects;
using HospitalManagement.Domain.Scheduling.Rooms.Aggregates;
using HospitalManagement.Domain.Scheduling.Rooms.Enums;
using HospitalManagement.Domain.Scheduling.Rooms.ValueObjects;
using HospitalManagement.Domain.UserAccounts.Aggregates;
using HospitalManagement.Domain.UserAccounts.Enums;
using HospitalManagement.Infrastructure;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace HospitalManagement.Scheduling.Tests;

public sealed class PostgresFactAttribute : FactAttribute
{
    internal const string ConnectionVariable = "CAP_SCHEDULING_TEST_CONNECTION";

    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionVariable)))
        {
            Skip = $"Set {ConnectionVariable} to an explicitly disposable migrated PostgreSQL database.";
        }
    }
}

[Trait("Category", "PostgreSQL")]
public sealed partial class PostgresSchedulingTests
{
    private static readonly DateTimeOffset Start = new(DateTime.UtcNow.Date.AddDays(3).AddHours(9));
    private static readonly VisitSchedulingRequirements Requirements = new(VisitType.Consultation, true, true);

    [PostgresFact]
    public Task ConcurrentDoctorUseCommitsOnlyOneAppointment() => VerifyCompetingWritesAsync("doctor");

    [PostgresFact]
    public Task ConcurrentRoomUseCommitsOnlyOneAppointment() => VerifyCompetingWritesAsync("room");

    [PostgresFact]
    public Task ConcurrentNurseUseCommitsOnlyOneAppointment() => VerifyCompetingWritesAsync("nurse");

    [PostgresFact]
    public Task ConcurrentPatientUseCommitsOnlyOneAppointment() => VerifyCompetingWritesAsync("patient");

    [PostgresFact]
    public async Task IndependentResourcesCanCommitConcurrentlyAtOneFacility()
    {
        await using var fixture = await Fixture.CreateAsync();
        var first = fixture.Appointment(0);
        var second = fixture.Appointment(1);
        await using var scope = fixture.Services.CreateAsyncScope();
        var unit = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        await unit.BeginTransactionAsync();
        Assert.True((await StageAsync(scope, first)).IsSchedulable);
        await unit.SaveChangesAsync();

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        Assert.True((await TryReserveAsync(fixture, second, timeout.Token)).IsSchedulable);
        await unit.CommitTransactionAsync();

        await using var check = fixture.Services.CreateAsyncScope();
        var db = check.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        Assert.Equal(2, await db.Appointments.CountAsync(item => item.Id == first.Id || item.Id == second.Id));
    }

    [PostgresFact]
    public async Task SavedAppointmentDisappearsOnRollbackAndScopeCannotSaveAgain()
    {
        await using var fixture = await Fixture.CreateAsync();
        var appointment = fixture.Appointment(0);
        await using var scope = fixture.Services.CreateAsyncScope();
        var unit = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();

        await unit.BeginTransactionAsync();
        Assert.True((await StageAsync(scope, appointment)).IsSchedulable);
        await unit.SaveChangesAsync();
        Assert.True(await db.Appointments.AnyAsync(item => item.Id == appointment.Id));
        await unit.RollbackTransactionAsync();

        Assert.Empty(db.ChangeTracker.Entries());
        await Assert.ThrowsAsync<InvalidOperationException>(() => unit.SaveChangesAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => unit.BeginTransactionAsync());

        await using var check = fixture.Services.CreateAsyncScope();
        Assert.False(await check.ServiceProvider.GetRequiredService<HospitalManagementDbContext>()
            .Appointments.AnyAsync(item => item.Id == appointment.Id));
        Assert.True((await TryReserveAsync(fixture, appointment, CancellationToken.None)).IsSchedulable);
    }

    [PostgresFact]
    public async Task StagingCannotBeSavedUnderAnotherTransaction()
    {
        await using var fixture = await Fixture.CreateAsync();
        var appointment = fixture.Appointment(0);
        await using var scope = fixture.Services.CreateAsyncScope();
        var unit = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();

        await unit.BeginTransactionAsync();
        Assert.True((await StageAsync(scope, appointment)).IsSchedulable);
        var original = db.Database.CurrentTransaction!;
        await original.RollbackAsync();
        await original.DisposeAsync();
        await using var replacement = await db.Database.BeginTransactionAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        Assert.Empty(db.ChangeTracker.Entries());
        await replacement.RollbackAsync();
    }

    [PostgresFact]
    public async Task ChangedScheduleAndMissingTransactionCannotBeSaved()
    {
        await using var fixture = await Fixture.CreateAsync();
        var appointment = fixture.Appointment(0);
        await using var scope = fixture.Services.CreateAsyncScope();
        var unit = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        await Assert.ThrowsAsync<InvalidOperationException>(() => StageAsync(scope, appointment));

        await unit.BeginTransactionAsync();
        Assert.True((await StageAsync(scope, appointment)).IsSchedulable);
        appointment.Reschedule(new(Start.AddHours(1), Start.AddHours(2)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => unit.SaveChangesAsync());
        await unit.RollbackTransactionAsync();
    }

    [PostgresFact]
    public async Task ProvisioningIsReplaySafeAndRejectsInvalidBatchesAndActiveClosures()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.ImportAsync(fixture.Batch);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Equal(6, await db.Availability.CountAsync(item => item.FacilityId == fixture.Facility.Id ||
            item.ResourceId == fixture.Rooms[0].Id || item.ResourceId == fixture.Rooms[1].Id));

        var day = DateOnly.FromDateTime(Start.UtcDateTime);
        var good = new FacilityProvisioningInput(fixture.Facility.Id, Overrides: [new(day.AddDays(1), [])]);
        var invalid = new FacilityProvisioningInput(Guid.NewGuid());
        await Assert.ThrowsAsync<SchedulingProvisioningException>(() => fixture.ImportAsync(new([good, invalid])));
        Assert.Empty(await db.Set<HospitalManagement.Infrastructure.Persistence.Entities.FacilityOverrideRow>()
            .Where(item => item.FacilityId == fixture.Facility.Id).ToListAsync());

        var offsetless = fixture.Batch.Facilities[0] with
        {
            Availability = [new(AvailabilityResourceType.Doctor, fixture.Doctors[0].Id,
                "2027-01-05T09:00:00", "2027-01-05T10:00:00Z")]
        };
        await Assert.ThrowsAsync<SchedulingProvisioningException>(() => fixture.ImportAsync(new([offsetless])));

        Assert.True((await TryReserveAsync(fixture, fixture.Appointment(0), CancellationToken.None)).IsSchedulable);
        var closure = new FacilityProvisioningInput(fixture.Facility.Id, Overrides: [new(day, [])]);
        await Assert.ThrowsAsync<SchedulingProvisioningException>(() => fixture.ImportAsync(new([closure])));
        Assert.Empty(await db.Set<HospitalManagement.Infrastructure.Persistence.Entities.FacilityOverrideRow>()
            .Where(item => item.FacilityId == fixture.Facility.Id).ToListAsync());
    }

    [PostgresFact]
    public async Task MissingRequiredNurseAndUnknownEquipmentFailClosed()
    {
        await using var fixture = await Fixture.CreateAsync();
        await using var scope = fixture.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<ISchedulingService>();
        var appointment = fixture.Appointment(0);
        var resources = SchedulingResources.From(appointment);
        var missingNurse = await service.ValidateAsync(
            new(resources with { NurseId = null }, appointment.Schedule, Requirements), CancellationToken.None);
        Assert.Equal(SchedulingFailure.RequiredResourceMissing, missingNurse.Failure);

        var equipped = Requirements with { AdditionalResources = [new ResourceRequirement("Untracked equipment", 2)] };
        var unsupported = await service.ValidateAsync(new(resources, appointment.Schedule, equipped), CancellationToken.None);
        Assert.Equal(SchedulingFailure.UnsupportedRequiredResource, unsupported.Failure);
        Assert.Equal(2, unsupported.RequiredQuantity);
    }

    [PostgresFact]
    public async Task FacilityAssignmentDoesNotSupplyAvailabilityFromAnotherFacility()
    {
        await using var fixture = await Fixture.CreateAsync();
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var other = new Facility("Other scheduling facility", new("2 Test Drive", "Test City", "", "", "US"),
            new(new PhoneNumber("5551234567")));
        db.Facilities.Add(other);
        await db.SaveChangesAsync();

        var home = fixture.Batch.Facilities[0];
        var policy = new FacilityProvisioningInput(other.Id, home.TimeZoneId, home.WeeklyHours, home.SupportedVisitTypes);
        await fixture.ImportAsync(new([policy]));

        var service = scope.ServiceProvider.GetRequiredService<ISchedulingService>();
        var candidate = new SchedulingCandidate(
            new(fixture.Patients[0].Id, other.Id, fixture.Doctors[0].Id, null, null),
            new(Start, Start.AddHours(1)), new(VisitType.Consultation));
        Assert.Equal(SchedulingFailure.ClinicianNotAssigned, (await service.ValidateAsync(candidate, CancellationToken.None)).Failure);

        await fixture.ImportAsync(new([new(other.Id, DoctorIds: [fixture.Doctors[0].Id])]));
        Assert.Equal(SchedulingFailure.IncompleteAvailability, (await service.ValidateAsync(candidate, CancellationToken.None)).Failure);
    }

    private static async Task VerifyCompetingWritesAsync(string resource)
    {
        await using var fixture = await Fixture.CreateAsync();
        var first = fixture.Appointment(0);
        var second = fixture.Appointment(1, resource);
        await using var firstScope = fixture.Services.CreateAsyncScope();
        var firstUnit = firstScope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await firstUnit.BeginTransactionAsync(timeout.Token);
        Assert.True((await StageAsync(firstScope, first)).IsSchedulable);
        await firstUnit.SaveChangesAsync(timeout.Token);

        await using var secondScope = fixture.Services.CreateAsyncScope();
        var secondUnit = secondScope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var secondDb = secondScope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        await secondUnit.BeginTransactionAsync(timeout.Token);
        var processId = ((NpgsqlConnection)secondDb.Database.GetDbConnection()).ProcessID;
        var competing = secondScope.ServiceProvider.GetRequiredService<ISchedulingService>()
            .ValidateAndStageAsync(second, Requirements, timeout.Token);
        try
        {
            var firstDb = firstScope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
            while (!competing.IsCompleted && !await firstDb.Database.SqlQuery<bool>(
                $"""SELECT EXISTS (SELECT 1 FROM pg_locks WHERE pid = {processId} AND locktype = 'advisory' AND NOT granted) AS "Value" """)
                .SingleAsync(timeout.Token))
            {
                await Task.Delay(25, timeout.Token);
            }

            Assert.False(competing.IsCompleted);
        }
        finally
        {
            await firstUnit.CommitTransactionAsync();
        }

        Assert.Equal(SchedulingFailure.ReservationConflict, (await competing).Failure);
        await secondUnit.RollbackTransactionAsync();
        await using var check = fixture.Services.CreateAsyncScope();
        var db = check.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        Assert.Equal(first.Id, await db.Appointments.Where(item => item.Id == first.Id || item.Id == second.Id)
            .Select(item => item.Id).SingleAsync(timeout.Token));
    }

    private static Task<SchedulingValidationResult> StageAsync(AsyncServiceScope scope, Appointment appointment) =>
        scope.ServiceProvider.GetRequiredService<ISchedulingService>()
            .ValidateAndStageAsync(appointment, Requirements, CancellationToken.None);

    private static async Task<SchedulingValidationResult> TryReserveAsync(
        Fixture fixture, Appointment appointment, CancellationToken cancellationToken)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var unit = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        await unit.BeginTransactionAsync(cancellationToken);
        var committed = false;
        try
        {
            var result = await scope.ServiceProvider.GetRequiredService<ISchedulingService>()
                .ValidateAndStageAsync(appointment, Requirements, cancellationToken);
            if (result.IsSchedulable)
            {
                await unit.SaveChangesAsync(cancellationToken);
                await unit.CommitTransactionAsync(cancellationToken);
                committed = true;
            }

            return result;
        }
        finally
        {
            if (!committed)
            {
                await unit.RollbackTransactionAsync(CancellationToken.None);
            }
        }
    }

    private sealed record Fixture(ServiceProvider Services, Facility Facility, Patient[] Patients,
        Doctor[] Doctors, Nurse[] Nurses, Room[] Rooms, SchedulingProvisioningInput Batch) : IAsyncDisposable
    {
        public static async Task<Fixture> CreateAsync(
            AppointmentProposalOptions? proposalOptions = null, bool laterPreferredDoctor = false,
            Action<IServiceCollection>? configure = null, string otherDoctorDepartment = "General Medicine")
        {
            var settings = new PortalSettings(new("Scheduling tests", new("scheduling@example.test"), "5551234567"),
                new(0, 60, 24), new(false, true, false, false, false));
            var registration = new ServiceCollection();
            registration.AddLogging();
            registration.AddApplication();
            registration.AddSingleton(new AppointmentRequestOptions(settings.Id));
            if (proposalOptions is not null)
            {
                registration.AddSingleton(proposalOptions);
            }
            registration.AddSingleton<TimeProvider>(new FixedClock(Start.AddDays(-1)));
            registration.AddInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:HospitalManagementConnection"] = Environment.GetEnvironmentVariable(
                    PostgresFactAttribute.ConnectionVariable)
            }).Build());
            configure?.Invoke(registration);

            var provider = registration.BuildServiceProvider();
            try
            {
                await using var scope = provider.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
                var facility = new Facility("Scheduling tests", new("1 Test Drive", "Test City", "", "", "US"),
                    new(new PhoneNumber("5551234567")));
                var patients = new List<Patient>();
                var doctors = new List<Doctor>();
                var nurses = new List<Nurse>();
                var rooms = new List<Room>();
                for (var index = 0; index < 2; index++)
                {
                    var patient = Account(UserRole.Patient);
                    var doctor = Account(UserRole.Doctor);
                    var nurse = Account(UserRole.Nurse);
                    db.UserAccounts.AddRange(patient, doctor, nurse);
                    patients.Add(new(patient.Id, new("Test", "Patient", new(1990, 1, 1)),
                        new(patient.Email, new("5551234567"), null)));
                    doctors.Add(new(doctor.Id, "Test", "Doctor", index == 0 ? "General Medicine" : otherDoctorDepartment));
                    nurses.Add(new(nurse.Id, "Test", "Nurse"));
                    rooms.Add(new(facility.Id, $"Room {index}", RoomType.Consultation, 4));
                }

                db.Facilities.Add(facility);
                db.PortalSettings.Add(settings);
                db.Patients.AddRange(patients);
                db.Doctors.AddRange(doctors);
                db.Nurses.AddRange(nurses);
                db.Rooms.AddRange(rooms);
                await db.SaveChangesAsync();

                var periods = doctors.Select((doctor, index) =>
                        Period(AvailabilityResourceType.Doctor, doctor.Id, laterPreferredDoctor && index == 0))
                    .Concat(nurses.Select(nurse => Period(AvailabilityResourceType.Nurse, nurse.Id)))
                    .Concat(rooms.Select(room => Period(AvailabilityResourceType.Room, room.Id))).ToArray();
                var input = new SchedulingProvisioningInput([new(facility.Id, "Etc/UTC",
                    [new(Start.DayOfWeek, 480, 1080)], [VisitType.Consultation],
                    DoctorIds: doctors.Select(doctor => doctor.Id).ToArray(),
                    NurseIds: nurses.Select(nurse => nurse.Id).ToArray(), Availability: periods)]);
                var fixture = new Fixture(provider, facility, patients.ToArray(), doctors.ToArray(), nurses.ToArray(), rooms.ToArray(), input);
                await fixture.ImportAsync(input);
                return fixture;
            }
            catch
            {
                await provider.DisposeAsync();
                throw;
            }
        }

        public Appointment Appointment(int index, string? shared = null) =>
            new(Patients[shared == "patient" ? 0 : index].Id,
                Doctors[shared == "doctor" ? 0 : index].Id, Facility.Id,
                Rooms[shared == "room" ? 0 : index].Id, new(Start, Start.AddHours(1)), "Test appointment",
                nurseId: Nurses[shared == "nurse" ? 0 : index].Id);

        public async Task ImportAsync(SchedulingProvisioningInput input)
        {
            await using var scope = Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ISchedulingProvisioningService>().ImportAsync(input, CancellationToken.None);
        }

        public ValueTask DisposeAsync() => Services.DisposeAsync();

        private static UserAccount Account(UserRole role) =>
            new(new($"scheduling-{Guid.NewGuid():N}@example.test"), new("test-only"), role);

        private static AvailabilityInput Period(AvailabilityResourceType type, Guid id, bool startsLater = false) =>
            new(type, id, Start.AddHours(startsLater ? 0.25 : -1).ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture),
                Start.AddHours(3).ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture));
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
