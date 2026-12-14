using Microsoft.EntityFrameworkCore;
using HospitalManagement.Infrastructure.Repositories.AppointmentRequests;
using HospitalManagement.Infrastructure.Repositories.Appointments;
using HospitalManagement.Infrastructure.Repositories.Notifications;
using HospitalManagement.Infrastructure.Repositories.PortalConfiguration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using HospitalManagement.Infrastructure.Repositories.UserAccounts;
using HospitalManagement.Infrastructure.Repositories.Patients;
using HospitalManagement.Infrastructure.Repositories.Doctors;
using HospitalManagement.Infrastructure.Repositories.Nurses;
using HospitalManagement.Infrastructure.Repositories.Administrators;

using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Security;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;


using HospitalManagement.Infrastructure.Persistence.Context;
using HospitalManagement.Infrastructure.Persistence;
using HospitalManagement.Infrastructure.Security;
using HospitalManagement.Infrastructure.Authentication;
using HospitalManagement.Infrastructure.Repositories.StaffMembers;
using HospitalManagement.Infrastructure.Repositories.Authentication;
using HospitalManagement.Infrastructure.Repositories.Triage;
using HospitalManagement.Infrastructure.ExternalServices.Triage;
using HospitalManagement.Application.Features.Triage.Interfaces;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Infrastructure.Repositories.Scheduling;
using HospitalManagement.Infrastructure.Scheduling;

namespace HospitalManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(
            "HospitalManagementConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "HospitalManagementConnection connection string is not configured.");
        }

        services.AddDbContext<HospitalManagementDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
        });

        services.AddScoped<ICreateUserAccountRepository, CreateUserAccountRepository>();

        services.AddScoped<ICreatePatientRepository, CreatePatientRepository>();
        services.AddScoped<IAppointmentRequestRepository, AppointmentRequestRepository>();
        services.AddScoped<IAppointmentConfirmationRepository, AppointmentConfirmationRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<ISchedulingRepository, SchedulingRepository>();
        services.AddSingleton<IFacilityTimeZone, TzdbFacilityTimeZone>();
        services.AddScoped<ITriageAssessmentRepository, TriageAssessmentRepository>();
        services.Configure<PythonInferenceOptions>(configuration.GetSection("PythonService"));
        services.AddHttpClient<IClinicalInferenceClient, PythonInferenceClient>(client =>
                client.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
            .RemoveAllLoggers();
        services.AddScoped<IAppointmentPreferenceRepository, AppointmentPreferenceRepository>();
        services.AddScoped<IAppointmentClinicalCatalogueRepository, AppointmentClinicalCatalogueRepository>();
        services.AddScoped<IPortalSettingsRepository, PortalSettingsRepository>();
        services.AddScoped<IPatientProfileRepository, PatientProfileRepository>();
        services.AddScoped<IPatientDirectoryRepository, PatientDirectoryRepository>();
        services.AddScoped<IUserDirectoryRepository, UserDirectoryRepository>();
        services.AddScoped<ICreateDoctorRepository, CreateDoctorRepository>();
        services.AddScoped<ICreateNurseRepository, CreateNurseRepository>();
        services.AddScoped<ICreateAdministratorRepository, CreateAdministratorRepository>();
        services.AddScoped<ICreateStaffMemberRepository,CreateStaffMemberRepository>();
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        
        // JWT configuration
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        // JWT token generator
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        // Refresh token generator
        services.AddSingleton<IRefreshTokenGenerator, RefreshTokenGenerator>();

        return services;
    }
}
