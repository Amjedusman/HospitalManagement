using HospitalManagement.Domain.Administrators.Aggregates;
using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Billing.Aggregates;
using HospitalManagement.Domain.ClinicalRecords.Aggregates;
using HospitalManagement.Domain.Communication.Aggregates;
using HospitalManagement.Domain.Documents.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Aggregates;
using HospitalManagement.Domain.Insurance.Aggregates;
using HospitalManagement.Domain.Medications.Aggregates;
using HospitalManagement.Domain.Notifications.Aggregates;
using HospitalManagement.Domain.Patients.Aggregates;
using HospitalManagement.Domain.Payments.Aggregates;
using HospitalManagement.Domain.PortalConfiguration.Aggregates;
using HospitalManagement.Domain.RefillRequests.Aggregates;
using HospitalManagement.Domain.Reminders.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Aggregates;
using HospitalManagement.Domain.Scheduling.Facilities.Aggregates;
using HospitalManagement.Domain.Scheduling.Rooms.Aggregates;
using HospitalManagement.Domain.Triage.Aggregates;
using HospitalManagement.Domain.UserAccounts.Aggregates;
using HospitalManagement.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Persistence.Context;

public sealed partial class HospitalManagementDbContext : DbContext
{
    public HospitalManagementDbContext(
        DbContextOptions<HospitalManagementDbContext> options)
        : base(options)
    {
    }

    public DbSet<Administrator> Administrators => Set<Administrator>();
    public DbSet<AppointmentRequest> AppointmentRequests => Set<AppointmentRequest>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<ClinicalRecord> ClinicalRecords => Set<ClinicalRecord>();
    public DbSet<MessageThread> MessageThreads => Set<MessageThread>();
    public DbSet<PatientDocument> PatientDocuments => Set<PatientDocument>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Nurse> Nurses => Set<Nurse>();
    public DbSet<StaffMember> StaffMembers => Set<StaffMember>();
    public DbSet<InsurancePolicy> InsurancePolicies => Set<InsurancePolicy>();
    public DbSet<Medication> Medications => Set<Medication>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PortalSettings> PortalSettings => Set<PortalSettings>();
    public DbSet<RefillRequest> RefillRequests => Set<RefillRequest>();
    public DbSet<Reminder> Reminders => Set<Reminder>();
    public DbSet<Availability> Availability => Set<Availability>();
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<TriageAssessment> TriageAssessments => Set<TriageAssessment>();
    public DbSet<RefreshTokenRecord> RefreshTokens => Set<RefreshTokenRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(HospitalManagementDbContext).Assembly);

    }
}
