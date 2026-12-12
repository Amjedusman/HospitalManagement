using Microsoft.Extensions.DependencyInjection;
using HospitalManagement.Application.Features.AppointmentRequests.Interfaces;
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

namespace HospitalManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        // Register Application Layer dependencies here
        services.AddScoped<ICreatePatientService, CreatePatientService>();
        services.AddScoped<IPatientProfileService, PatientProfileService>();
        services.AddScoped<IAppointmentRequestService, AppointmentRequestService>();
        services.AddScoped<IProcessTriageService, ProcessTriageService>();
        services.AddScoped<ICreateDoctorService, CreateDoctorService>();
        services.AddScoped<ICreateNurseService, CreateNurseService>();
        services.AddScoped<ICreateAdministratorService, CreateAdministratorService>();
        services.AddScoped<ICreateStaffMemberService, CreateStaffMemberService>();
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }
}
