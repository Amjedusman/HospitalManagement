using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Abstractions.Security;
using HospitalManagement.Application.Features.Scheduling.Interfaces;

using HospitalManagement.Application.Features.Nurses.DTO.Requests;
using HospitalManagement.Application.Features.Nurses.DTO.Responses;
using HospitalManagement.Application.Features.Nurses.Interfaces;

using HospitalManagement.Domain.UserAccounts.Aggregates;
using HospitalManagement.Domain.UserAccounts.Enums;
using HospitalManagement.Domain.UserAccounts.ValueObjects;

using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Aggregates;

namespace HospitalManagement.Application.Features.Nurses.Services;

public sealed class CreateNurseService : ICreateNurseService
{
    private readonly ICreateUserAccountRepository _createUserAccountRepository;
    private readonly ICreateNurseRepository _createNurseRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IClinicianFacilityService _clinicianFacilities;

    public CreateNurseService(
        ICreateUserAccountRepository createUserAccountRepository,
        ICreateNurseRepository createNurseRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IClinicianFacilityService clinicianFacilities)
    {
        _createUserAccountRepository = createUserAccountRepository;
        _createNurseRepository = createNurseRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _clinicianFacilities = clinicianFacilities;
    }

    public async Task<RegisterNurseResponse> RegisterAsync(
        RegisterNurseRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            var facilityIds = await _clinicianFacilities.ValidateAndLockAsync(request.Nurse.FacilityIds, cancellationToken);

            // 1. Create EmailAddress value object

            var accountEmail = new EmailAddress(
                request.Account.Email);

            // 2. Hash the password

            var passwordHash = _passwordHasher.HashPassword(
                request.Account.Password);

            // 3. Create UserAccount aggregate

            var userAccount = new UserAccount(
                accountEmail,
                passwordHash,
                UserRole.Nurse);

            // 4. Add UserAccount to repository

            await _createUserAccountRepository.AddAsync(
                userAccount,
                cancellationToken);

            // 5. Save UserAccount first

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            // 6. Create Nurse aggregate

            // NursingSpecialties and Qualifications are intentionally
            // not provided during registration.

            var nurse = new Nurse(
                userAccount.Id,
                request.Nurse.FirstName,
                request.Nurse.LastName);

            // 7. Add Nurse to repository

            await _createNurseRepository.AddAsync(
                nurse,
                cancellationToken);
            _clinicianFacilities.AssignNurse(nurse.Id, facilityIds);

            // 8. Save Nurse

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            // 9. Commit transaction

            await _unitOfWork.CommitTransactionAsync(
                cancellationToken);

            // 10. Return response

            return new RegisterNurseResponse
            {
                NurseId = nurse.Id,
                UserAccountId = userAccount.Id,
                AccountEmail = userAccount.Email.Value,
                Role = userAccount.Role.ToString(),
                FirstName = nurse.FirstName,
                LastName = nurse.LastName,
                CreatedAt = nurse.CreatedAt,
                FacilityIds = facilityIds
            };
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(
                CancellationToken.None);

            throw;
        }
    }
}
