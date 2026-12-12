namespace HospitalManagement.Application.Features.Patients.DTO.Responses;

public sealed record PatientProfileResponse(
    PatientProfileDemographicsResponse Demographics,
    PatientProfileContactResponse ContactInformation,
    PatientProfileEmergencyContactResponse? EmergencyContact);

public sealed record PatientProfileDemographicsResponse(
    string FirstName, string LastName, DateOnly DateOfBirth);

public sealed record PatientProfileContactResponse(
    string Email, string PhoneNumber, PatientProfileAddressResponse? Address);

public sealed record PatientProfileAddressResponse(
    string Street, string City, string Country, string State, string PostalCode);

public sealed record PatientProfileEmergencyContactResponse(
    string Name, string Relationship, string PhoneNumber);
