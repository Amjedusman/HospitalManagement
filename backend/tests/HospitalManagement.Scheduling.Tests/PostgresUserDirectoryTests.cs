using System.Data;
using System.Text.Json;
using HospitalManagement.Application;
using HospitalManagement.Application.Features.Administrators.Interfaces;
using HospitalManagement.Application.Features.Doctors.Interfaces;
using HospitalManagement.Application.Features.Nurses.Interfaces;
using HospitalManagement.Application.Features.Patients.Interfaces;
using HospitalManagement.Application.Features.StaffMembers.Interfaces;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Domain.Scheduling.Facilities.Entities;
using HospitalManagement.Domain.UserAccounts.Aggregates;
using HospitalManagement.Domain.UserAccounts.Enums;
using HospitalManagement.Infrastructure;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagement.Scheduling.Tests;

[Trait("Category", "PostgreSQL")]
public sealed class PostgresUserDirectoryTests
{
    [PostgresFact]
    public async Task RegisteredAccountsAreProjectedWithRoleSpecificFieldsAndGlobalCounts()
    {
        await using var provider = Services();
        var facilities = await PostgresDoctorRegistrationTests.SeedRegistrationFacilitiesAsync(provider);
        await using var scope = provider.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var prefix = $"Directory_%{Guid.NewGuid():N}";
        const string password = "Synthetic-Demo-123!";
        var patient = await services.GetRequiredService<ICreatePatientService>().RegisterAsync(new()
        {
            Account = new() { Email = Email("patient"), Password = password },
            Demographics = new() { FirstName = prefix, LastName = "Patient", DateOfBirth = new(1990, 1, 2) },
            ContactInformation = new() { PhoneNumber = "5551234567" }
        });
        var doctor = await services.GetRequiredService<ICreateDoctorService>().RegisterAsync(new()
        {
            Account = new() { Email = Email("doctor"), Password = password },
            Doctor = new() { FirstName = prefix, LastName = "Doctor", Department = "Cardiology", FacilityIds = facilities }
        });
        var nurse = await services.GetRequiredService<ICreateNurseService>().RegisterAsync(new()
        {
            Account = new() { Email = Email("nurse"), Password = password },
            Nurse = new() { FirstName = prefix, LastName = "Nurse", FacilityIds = facilities }
        });
        var staff = await services.GetRequiredService<ICreateStaffMemberService>().RegisterAsync(new()
        {
            Account = new() { Email = Email("staff"), Password = password },
            StaffMember = new() { FirstName = prefix, LastName = "Staff", StaffRole = "Receptionist" }
        });
        var admin = await services.GetRequiredService<ICreateAdministratorService>().RegisterAsync(new()
        {
            Account = new() { Email = Email("admin"), Password = password },
            Administrator = new() { FirstName = prefix, LastName = "Admin" }
        });
        var db = services.GetRequiredService<HospitalManagementDbContext>();
        var nurseAssignments = await db.Set<NurseFacilityAssignment>().Where(item => item.NurseId == nurse.NurseId)
            .Select(item => item.FacilityId).ToListAsync();
        Assert.Equal(facilities.Order(), nurseAssignments.Order());
        Assert.False(await db.Availability.AnyAsync(item => item.ResourceId == nurse.NurseId));
        var duplicate = new Doctor(doctor.UserAccountId, prefix, "Doctor alternate", "Radiology");
        db.Doctors.Add(duplicate);
        db.UserAccounts.Add(new UserAccount(new(Email("orphan")), new("not-a-login-hash"), UserRole.Doctor));
        db.UserAccounts.Add(new UserAccount(new(Email("literal-near-match")), new("not-a-login-hash"), UserRole.Nurse));
        var nearMatch = new UserAccount(new($"{prefix.Replace("_%", "XY").ToLowerInvariant()}-orphan@example.test"),
            new("not-a-login-hash"), UserRole.Doctor);
        db.UserAccounts.Add(nearMatch);
        await db.SaveChangesAsync();

        await using var snapshot = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        var directory = services.GetRequiredService<IUserDirectoryService>();
        var all = await directory.ListAsync(new(null, prefix.ToUpperInvariant()), default);
        Assert.Equal(7, all.Items.Count);
        Assert.Equal(5, all.Items.Select(row => row.Role).Distinct().Count());
        Assert.DoesNotContain(all.Items, row => row.UserId == nearMatch.Id);
        var doctors = await directory.ListAsync(new("doctor", prefix), default);
        Assert.Equal(all.Counts, doctors.Counts);
        Assert.Equal(2, doctors.Items.Count);
        var doctorRow = Assert.Single(doctors.Items, row => row.UserId == doctor.UserAccountId);
        Assert.Equal(new[] { doctor.DoctorId, duplicate.Id }.OrderBy(id => id).First(), doctorRow.ProfileId);
        Assert.Equal(doctorRow.ProfileId == doctor.DoctorId ? "Cardiology" : "Radiology", doctorRow.Department);
        Assert.Equal(doctorRow.Department, (await directory.FindAsync(doctor.UserAccountId, default))?.User.Department);
        Assert.Null(Assert.Single(doctors.Items, row => row.Email == Email("orphan")).ProfileId);
        Assert.Equal(nurse.NurseId, Assert.Single(all.Items, row => row.Role == UserRole.Nurse && row.ProfileId.HasValue).ProfileId);
        Assert.Equal(admin.AdministratorId, Assert.Single(all.Items, row => row.Role == UserRole.Administrator).ProfileId);
        Assert.Equal("Receptionist", (await directory.FindAsync(staff.UserAccountId, default))?.User.StaffRole);
        var details = await directory.FindAsync(patient.UserAccountId, default);
        Assert.NotNull(details);
        Assert.Equal(new DateOnly(1990, 1, 2), details.DateOfBirth);
        Assert.Equal("5551234567", details.PhoneNumber);
        var json = JsonSerializer.Serialize(details);
        Assert.DoesNotContain("Password", json);
        Assert.DoesNotContain("EmergencyContact", json);
        Assert.DoesNotContain("Triage", json);
        Assert.Null(await directory.FindAsync(Guid.NewGuid(), default));
        await Assert.ThrowsAsync<System.ComponentModel.DataAnnotations.ValidationException>(() => directory.FindAsync(Guid.Empty, default));
        await Assert.ThrowsAsync<System.ComponentModel.DataAnnotations.ValidationException>(() => directory.ListAsync(new("1", null), default));
        await Assert.ThrowsAsync<System.ComponentModel.DataAnnotations.ValidationException>(() => directory.ListAsync(new(null, null, 0), default));

        var patientDirectory = services.GetRequiredService<IPatientDirectoryService>();
        var patients = await patientDirectory.ListAsync(prefix, 1, default);
        Assert.Equal(patient.PatientId, Assert.Single(patients.Items).PatientId);
        Assert.DoesNotContain("DateOfBirth", JsonSerializer.Serialize(patients));
        Assert.DoesNotContain("Phone", JsonSerializer.Serialize(patients));

        string Email(string suffix) => $"{prefix.ToLowerInvariant()}-{suffix}@example.test";
    }

    [PostgresFact]
    public async Task PagesHaveStableNonOverlappingAccountOrder()
    {
        await using var provider = Services();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var prefix = $"DirectoryPage{Guid.NewGuid():N}";
        for (var number = 0; number < 26; number++)
            db.UserAccounts.Add(new UserAccount(new($"{prefix}-{number:D2}@example.test"), new("not-a-login-hash"), UserRole.Nurse));
        await db.SaveChangesAsync();

        await using var snapshot = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        var directory = scope.ServiceProvider.GetRequiredService<IUserDirectoryService>();
        var first = await directory.ListAsync(new("Nurse", prefix), default);
        var second = await directory.ListAsync(new("Nurse", prefix, 2), default);
        Assert.Equal(25, first.Items.Count);
        Assert.True(first.HasMore);
        Assert.False(second.HasMore);
        var last = Assert.Single(second.Items);
        Assert.EndsWith("-25@example.test", last.Email);
        Assert.DoesNotContain(first.Items, row => row.UserId == last.UserId);
        Assert.Equal(first.Counts, second.Counts);
    }

    private static ServiceProvider Services()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:HospitalManagementConnection"] =
                Environment.GetEnvironmentVariable(PostgresFactAttribute.ConnectionVariable)
        }).Build());
        return services.BuildServiceProvider();
    }
}
