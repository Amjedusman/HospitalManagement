using System.ComponentModel.DataAnnotations;
using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Patients.DTO.Requests;
using HospitalManagement.Application.Features.Patients.DTO.Responses;
using HospitalManagement.Application.Features.Patients.Interfaces;
using HospitalManagement.Domain.Patients.Aggregates;
using HospitalManagement.Domain.Patients.ValueObjects;
using EmailAddress = HospitalManagement.Domain.UserAccounts.ValueObjects.EmailAddress;

namespace HospitalManagement.Application.Features.Patients.Services;

internal sealed class PatientProfileService(
    IPatientProfileRepository repository,
    IUnitOfWork unitOfWork) : IPatientProfileService
{
    public async Task<PatientProfileResponse?> GetAsync(
        Guid userAccountId, CancellationToken cancellationToken)
    {
        var patient = await repository.FindByUserAccountIdAsync(userAccountId, cancellationToken);
        return patient is null ? null : ToResponse(patient);
    }

    public async Task<PatientProfileResponse?> UpdateAsync(
        Guid userAccountId, UpdatePatientProfileRequest request, CancellationToken cancellationToken)
    {
        var patient = await repository.FindByUserAccountIdAsync(userAccountId, cancellationToken);
        if (patient is null)
        {
            return null;
        }

        var demographics = new PatientDemographics(
            request.Demographics.FirstName,
            request.Demographics.LastName,
            request.Demographics.DateOfBirth ?? throw new ValidationException("Date of birth is required."));

        var address = request.ContactInformation.Address;
        var contact = new ContactInformation(
            new EmailAddress(request.ContactInformation.Email),
            new PhoneNumber(request.ContactInformation.PhoneNumber),
            address is null ? null : new Address(
                address.Street, address.City, address.State ?? "", address.PostalCode ?? "", address.Country));

        var emergency = request.EmergencyContact;
        var emergencyContact = emergency is null ? null : new EmergencyContact(
            emergency.Name, emergency.Relationship, new PhoneNumber(emergency.PhoneNumber));

        patient.UpdateDemographics(demographics);
        patient.UpdateContactInformation(contact);

        if (emergencyContact is not null)
        {
            patient.UpdateEmergencyContact(emergencyContact);
        }
        else if (patient.EmergencyContact is not null)
        {
            patient.RemoveEmergencyContact();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToResponse(patient);
    }

    private static PatientProfileResponse ToResponse(Patient patient)
    {
        var demographics = patient.Demographics;
        var contact = patient.ContactInformation;
        var address = contact.Address;
        var emergency = patient.EmergencyContact;

        return new PatientProfileResponse(
            new(demographics.FirstName, demographics.LastName, demographics.DateOfBirth),
            new(contact.Email.Value, contact.PhoneNumber.Value, address is null ? null :
                new(address.Street, address.City, address.Country, address.State, address.PostalCode)),
            emergency is null ? null : new(emergency.Name, emergency.Relationship, emergency.PhoneNumber.Value));
    }
}
