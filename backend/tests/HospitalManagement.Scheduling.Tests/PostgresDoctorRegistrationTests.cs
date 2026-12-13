using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using HospitalManagement.Application;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Doctors.DTO.Requests;
using HospitalManagement.Application.Features.Doctors.Interfaces;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Infrastructure;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagement.Scheduling.Tests;

[Trait("Category", "PostgreSQL")]
public sealed class PostgresDoctorRegistrationTests
{
    [PostgresFact]
    public async Task RegistrationReturnsAndPersistsTrimmedDepartment()
    {
        await using var provider = RegisterServices();
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var request = JsonSerializer.Deserialize<RegisterDoctorRequest>("""
            {
              "account": { "email": "department-wire@example.test", "password": "Synthetic-Test-123!" },
              "doctor": { "firstName": "Avery", "lastName": "Patel", "department": " General Medicine " }
            }
            """, options)!;
        request = request with { Account = request.Account with { Email = NewTestEmail() } };

        await using var registration = provider.CreateAsyncScope();
        var result = await registration.ServiceProvider.GetRequiredService<ICreateDoctorService>().RegisterAsync(request);
        using var response = JsonDocument.Parse(JsonSerializer.Serialize(result, options));
        Assert.Equal("General Medicine", response.RootElement.GetProperty("department").GetString());

        await using var verification = provider.CreateAsyncScope();
        var db = verification.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var saved = await db.Doctors.AsNoTracking().SingleAsync(doctor => doctor.Id == result.DoctorId);
        Assert.Equal(result.UserAccountId, saved.UserAccountId);
        Assert.Equal("General Medicine", saved.Department);
    }

    [PostgresFact]
    public async Task DoctorSaveFailureRollsBackAccountAndDoctor()
    {
        await using var provider = RegisterServices(failDoctorWrite: true);
        var request = CreateRequest("General Medicine");
        await using var registration = provider.CreateAsyncScope();
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            registration.ServiceProvider.GetRequiredService<ICreateDoctorService>().RegisterAsync(request));

        var failure = Assert.IsType<FailingDoctorRepository>(
            registration.ServiceProvider.GetRequiredService<ICreateDoctorRepository>());
        Assert.True(failure.AccountWasSaved);
        await using var verification = provider.CreateAsyncScope();
        var db = verification.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        Assert.False(await db.UserAccounts.AnyAsync(account => account.Email.Value == request.Account.Email));
        Assert.False(await db.Doctors.AnyAsync(doctor => doctor.Id == failure.DoctorId));
    }

    [PostgresFact]
    public async Task InvalidDepartmentReturnsValidationErrorAndRollsBackAccount()
    {
        await using var provider = RegisterServices();
        var request = CreateRequest(new string('A', 101));
        await using var registration = provider.CreateAsyncScope();
        await Assert.ThrowsAsync<ValidationException>(() =>
            registration.ServiceProvider.GetRequiredService<ICreateDoctorService>().RegisterAsync(request));

        await using var verification = provider.CreateAsyncScope();
        var db = verification.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        Assert.False(await db.UserAccounts.AnyAsync(account => account.Email.Value == request.Account.Email));
    }

    private static RegisterDoctorRequest CreateRequest(string department) => new()
    {
        Account = new() { Email = NewTestEmail(), Password = "Synthetic-Test-123!" },
        Doctor = new() { FirstName = "Avery", LastName = "Patel", Department = department }
    };

    private static string NewTestEmail() => $"doctor-department-{Guid.NewGuid():N}@example.test";

    private static ServiceProvider RegisterServices(bool failDoctorWrite = false)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:HospitalManagementConnection"] =
                Environment.GetEnvironmentVariable(PostgresFactAttribute.ConnectionVariable)
        }).Build());

        if (failDoctorWrite)
        {
            services.AddScoped<ICreateDoctorRepository, FailingDoctorRepository>();
        }

        return services.BuildServiceProvider();
    }

    private sealed class FailingDoctorRepository(HospitalManagementDbContext db) : ICreateDoctorRepository
    {
        public Guid DoctorId { get; private set; }
        public bool AccountWasSaved { get; private set; }

        public async Task AddAsync(Doctor doctor, CancellationToken cancellationToken = default)
        {
            DoctorId = doctor.Id;
            AccountWasSaved = await db.UserAccounts.AsNoTracking().AnyAsync(
                account => account.Id == doctor.UserAccountId, cancellationToken);
            db.Doctors.Add(doctor);
            await db.SaveChangesAsync(cancellationToken);
            throw new InvalidOperationException("Simulated failure after the doctor write.");
        }
    }
}
