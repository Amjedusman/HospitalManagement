using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using HospitalManagement.Application.Features.AppointmentRequests;
using HospitalManagement.Application.Features.AppointmentRequests.Interfaces;
using HospitalManagement.Application.Features.Appointments.Interfaces;
using HospitalManagement.Application.Features.Appointments.Services;
using HospitalManagement.Application.Features.AppointmentRequests.Services;
using HospitalManagement.Application.Features.Patients.Interfaces;
using HospitalManagement.Application.Features.Patients.Services;
using HospitalManagement.Application.Features.Doctors.Interfaces;
using HospitalManagement.Application.Features.Doctors.Services;
using HospitalManagement.Application.Features.Nurses.Interfaces;
using HospitalManagement.Application.Features.Nurses.Services;
using HospitalManagement.Application.Features.Administrators.Interfaces;
using HospitalManagement.Application.Features.Administrators.Services;
using HospitalManagement.Application.Features.StaffMembers.Interfaces;
using HospitalManagement.Application.Features.StaffMembers.Services;

using HospitalManagement.Application.Features.Authentication.Interfaces;
using HospitalManagement.Application.Features.Authentication.Services;
using HospitalManagement.Application.Features.Triage.Interfaces;
using HospitalManagement.Application.Features.Triage.Services;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Application.Features.Scheduling.Services;

namespace HospitalManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        // Register Application Layer dependencies here
        services.AddScoped<ICreatePatientService, CreatePatientService>();
        services.AddScoped<IPatientProfileService, PatientProfileService>();
        services.AddScoped<IPatientDirectoryService, PatientDirectoryService>();
        services.AddScoped<IAppointmentRequestService, AppointmentRequestService>();
        services.AddScoped<IAppointmentCancellationService, AppointmentCancellationService>();
        services.TryAddSingleton<AppointmentProposalOptions>();
        services.AddScoped<IAppointmentProposalService, AppointmentProposalService>();
        services.AddScoped<IAppointmentProposalResponseService, AppointmentProposalResponseService>();
        services.AddScoped<ProposalCandidateSearch>();
        services.AddScoped<ProposalArbitration>();
        services.AddScoped<IProcessTriageService, ProcessTriageService>();
        services.AddSchedulingProvisioning();
        services.AddScoped<ISchedulingService, SchedulingService>();
        services.AddScoped<IClinicianFacilityService, ClinicianFacilityService>();
        services.AddScoped<ICreateDoctorService, CreateDoctorService>();
        services.AddScoped<IDoctorAppointmentService, DoctorAppointmentService>();
        services.AddScoped<ICreateNurseService, CreateNurseService>();
        services.AddScoped<ICreateAdministratorService, CreateAdministratorService>();
        services.AddScoped<IUserDirectoryService, UserDirectoryService>();
        services.AddScoped<ICreateStaffMemberService, CreateStaffMemberService>();
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }

    public static IServiceCollection AddSchedulingProvisioning(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.TryAddSingleton(new AppointmentRequestOptions(null));
        services.AddScoped<ISchedulingProvisioningService, SchedulingProvisioningService>();
        return services;
    }
}
