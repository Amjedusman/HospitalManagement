using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace HospitalManagement.Application.Features.Patients.DTO.Requests;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdatePatientProfileRequest(
    [Required] PatientProfileDemographicsRequest Demographics,
    [Required] PatientProfileContactRequest ContactInformation,
    PatientProfileEmergencyContactRequest? EmergencyContact);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PatientProfileDemographicsRequest(
    [Required] string FirstName,
    [Required] string LastName,
    [Required] DateOnly? DateOfBirth);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PatientProfileContactRequest(
    [Required, EmailAddress] string Email,
    [Required] string PhoneNumber,
    PatientProfileAddressRequest? Address);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PatientProfileAddressRequest(
    [Required] string Street,
    [Required] string City,
    [Required] string Country,
    string? State,
    string? PostalCode);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PatientProfileEmergencyContactRequest(
    [Required] string Name,
    [Required] string Relationship,
    [Required] string PhoneNumber);
