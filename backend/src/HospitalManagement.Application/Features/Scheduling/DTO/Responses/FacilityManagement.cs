using HospitalManagement.Domain.Scheduling.Rooms.Enums;
using System.Text.Json.Serialization;

namespace HospitalManagement.Application.Features.Scheduling.DTO.Responses;

public sealed record FacilityDetails(Guid Id, string Name, string? City, string? Country, string? TimeZoneId);
public sealed record FacilityDoctor(Guid Id, string FirstName, string LastName, string Department);
public sealed record FacilityNurse(Guid Id, string FirstName, string LastName);
public sealed record FacilityRoom(Guid Id, string Name, [property: JsonConverter(typeof(JsonStringEnumConverter<RoomType>))] RoomType RoomType, int Capacity, bool IsActive);
public sealed record SeedAvailabilityResult(Guid FacilityId, DateOnly FirstDate, DateOnly LastDate,
    int DoctorsProcessed, int NursesProcessed, int RoomsProcessed, int SlotsCreated, int SlotsSkipped);
