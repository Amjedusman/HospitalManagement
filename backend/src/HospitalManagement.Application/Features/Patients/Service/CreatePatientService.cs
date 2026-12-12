using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Abstractions.Security;

using HospitalManagement.Application.Features.Patients.DTO.Requests;
using HospitalManagement.Application.Features.Patients.DTO.Responses;
using HospitalManagement.Application.Features.Patients.Interfaces;

using HospitalManagement.Domain.UserAccounts.Aggregates;
using HospitalManagement.Domain.UserAccounts.Enums;
using HospitalManagement.Domain.UserAccounts.ValueObjects;

using HospitalManagement.Domain.Patients.Aggregates;
using HospitalManagement.Domain.Patients.ValueObjects;

namespace HospitalManagement.Application.Features.Patients.Services;

public sealed class CreatePatientService : ICreatePatientService
{
    private readonly ICreateUserAccountRepository _createUserAccountRepository;
    private readonly ICreatePatientRepository _patientRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;

    public CreatePatientService(
        ICreateUserAccountRepository userAccountRepository,
        ICreatePatientRepository patientRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher)
    {
        _createUserAccountRepository = userAccountRepository;
        _patientRepository = patientRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
    }

    public async Task<RegisterPatientResponse> RegisterAsync(
        RegisterPatientRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            // 1. Create account value objects

            var accountEmail = new EmailAddress(
                request.Account.Email);

            var passwordHash = _passwordHasher.HashPassword(
                request.Account.Password);

            // 2. Create UserAccount Aggregate Root

            var userAccount = new UserAccount(
                accountEmail,
                passwordHash,
                UserRole.Patient);

            // 3. Add UserAccount

            await _createUserAccountRepository.AddAsync(
                userAccount,
                cancellationToken);

            // 4. Persist UserAccount FIRST

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            // 5. Create PatientDemographics

            var demographics = new PatientDemographics(
                request.Demographics.FirstName,
                request.Demographics.LastName,
                request.Demographics.DateOfBirth);

            // 6. Create Address only if provided

            Address? address = null;

            if (request.ContactInformation.Address is not null)
            {
                var addressRequest = request.ContactInformation.Address;

                address = new Address(
                    addressRequest.Street,
                    addressRequest.City,
                    addressRequest.State,
                    addressRequest.PostalCode,
                    addressRequest.Country);
            }

            // 7. Create Patient ContactInformation
            //
            // Contact email initially comes from the account email.
            // It can be changed later through another API.

            var contactInformation = new ContactInformation(
                accountEmail, new PhoneNumber( request.ContactInformation.PhoneNumber), address);

            // 8. Create EmergencyContact only if provided

            EmergencyContact? emergencyContact = null;

            if (request.EmergencyContact is not null)
            {
                emergencyContact = new EmergencyContact(
                    request.EmergencyContact.Name,
                    request.EmergencyContact.Relationship,
                    new PhoneNumber(
                        request.EmergencyContact.PhoneNumber));
            }

            // 9. Create Patient Aggregate Root

            var patient = new Patient(
                userAccount.Id,
                demographics,
                contactInformation,
                emergencyContact);

            // 10. Add Patient

            await _patientRepository.AddAsync(
                patient,
                cancellationToken);

            // 11. Persist Patient

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            // 12. Commit transaction

            await _unitOfWork.CommitTransactionAsync(
                cancellationToken);

            // 13. Return response

            return new RegisterPatientResponse
            {
                PatientId = patient.Id,
                UserAccountId = userAccount.Id,
                AccountEmail = userAccount.Email.Value,
                Role = userAccount.Role.ToString(),
                FullName = patient.Demographics.FullName,
                DateOfBirth = patient.Demographics.DateOfBirth,
                RegisteredAt = patient.RegisteredAt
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