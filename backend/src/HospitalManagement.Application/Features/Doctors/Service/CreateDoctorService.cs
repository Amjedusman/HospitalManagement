using System.ComponentModel.DataAnnotations;
using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Abstractions.Security;
using HospitalManagement.Application.Features.Scheduling.Interfaces;

using HospitalManagement.Application.Features.Doctors.DTO.Requests;
using HospitalManagement.Application.Features.Doctors.DTO.Responses;
using HospitalManagement.Application.Features.Doctors.Interfaces;

using HospitalManagement.Domain.UserAccounts.Aggregates;
using HospitalManagement.Domain.UserAccounts.Enums;
using HospitalManagement.Domain.UserAccounts.ValueObjects;

using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Exceptions;

namespace HospitalManagement.Application.Features.Doctors.Services;

public sealed class CreateDoctorService : ICreateDoctorService
{
    private readonly ICreateUserAccountRepository _createUserAccountRepository;
    private readonly ICreateDoctorRepository _createDoctorRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IClinicianFacilityService _clinicianFacilities;

    public CreateDoctorService(
        ICreateUserAccountRepository createUserAccountRepository,
        ICreateDoctorRepository createDoctorRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IClinicianFacilityService clinicianFacilities)
    {
        _createUserAccountRepository = createUserAccountRepository;
        _createDoctorRepository = createDoctorRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _clinicianFacilities = clinicianFacilities;
    }

    public async Task<RegisterDoctorResponse> RegisterAsync(
        RegisterDoctorRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            var facilityIds = await _clinicianFacilities.ValidateAndLockAsync(request.Doctor.FacilityIds, cancellationToken);

            // 1. Create account value objects

            var accountEmail = new EmailAddress(
                request.Account.Email);

            var passwordHash = _passwordHasher.HashPassword(
                request.Account.Password);

            // 2. Create UserAccount Aggregate Root
            //    The role must be Doctor.

            var userAccount = new UserAccount(
                accountEmail,
                passwordHash,
                UserRole.Doctor);

            // 3. Add UserAccount

            await _createUserAccountRepository.AddAsync(
                userAccount,
                cancellationToken);

            // 4. Persist UserAccount FIRST

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            // 5. Create Doctor Aggregate Root

            var doctor = new Doctor(
                userAccount.Id,
                request.Doctor.FirstName,
                request.Doctor.LastName,
                request.Doctor.Department);

            // 6. Add Doctor

            await _createDoctorRepository.AddAsync(
                doctor,
                cancellationToken);
            _clinicianFacilities.AssignDoctor(doctor.Id, facilityIds);

            // 7. Persist Doctor

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            // 8. Commit transaction

            await _unitOfWork.CommitTransactionAsync(
                cancellationToken);

            // 9. Return response

            return new RegisterDoctorResponse
            {
                DoctorId = doctor.Id,
                UserAccountId = userAccount.Id,
                AccountEmail = userAccount.Email.Value,
                Role = userAccount.Role.ToString(),
                FirstName = doctor.FirstName,
                LastName = doctor.LastName,
                Department = doctor.Department,
                CreatedAt = doctor.CreatedAt,
                FacilityIds = facilityIds
            };
        }
        catch (Exception exception)
        {
            await _unitOfWork.RollbackTransactionAsync(
                CancellationToken.None);

            if (exception is DoctorDomainException)
            {
                throw new ValidationException(exception.Message, exception);
            }

            throw;
        }
    }
}
