using System.Text.Json;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Infrastructure.Persistence.Configurations;

namespace HospitalManagement.Scheduling.Tests;

public sealed class ProposalJsonTests
{
    [Fact]
    public void ExistingProposalJsonWithoutNurseIsStillReadable()
    {
        const string json = """
            {"doctorId":"11111111-1111-1111-1111-111111111111","facilityId":"22222222-2222-2222-2222-222222222222",
             "roomId":null,"start":"2027-01-05T09:00:00Z","end":"2027-01-05T10:00:00Z",
             "expiresAt":"2027-01-04T10:00:00Z","status":"Pending","rejectionReason":null}
            """;

        var proposal = Read(json);
        Assert.Null(proposal.NurseId);
        Assert.Equal(ProposalStatus.Pending, proposal.Status);
        Assert.Equal(proposal, Read(Write(proposal)));
    }

    [Fact]
    public void DoctorlessProposalRoundTripsThroughExistingJsonConverter()
    {
        var now = DateTimeOffset.UtcNow;
        var proposal = new AppointmentProposal(null, Guid.NewGuid(), Guid.NewGuid(), now.AddDays(2),
            now.AddDays(2).AddMinutes(30), now.AddDays(1));

        var json = Write(proposal.Accept());
        using var document = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("doctorId").ValueKind);
        var accepted = Read(json);
        Assert.Null(accepted.DoctorId);
        Assert.Equal(proposal.RoomId, accepted.RoomId);
        Assert.Equal(ProposalStatus.Accepted, accepted.Status);
    }

    [Fact]
    public void ProposalTransitionsAndEfConverterPreserveNurse()
    {
        var nurseId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var proposal = new AppointmentProposal(Guid.NewGuid(), Guid.NewGuid(), null, now.AddDays(2),
            now.AddDays(2).AddHours(1), now.AddDays(1), nurseId: nurseId);

        foreach (var value in new[] { proposal, proposal.Accept(), proposal.Reject("Test rejection"), proposal.Expire() })
        {
            var json = Write(value);
            using var document = JsonDocument.Parse(json);
            Assert.Equal(nurseId, document.RootElement.GetProperty("nurseId").GetGuid());
            Assert.Equal(value, Read(json));
        }

        Assert.Throws<ArgumentException>(() => new AppointmentProposal(proposal.DoctorId, proposal.FacilityId,
            null, proposal.Start, proposal.End, proposal.ExpiresAt, nurseId: Guid.Empty));
    }

    private static AppointmentProposal Read(string json) =>
        Assert.IsType<AppointmentProposal>(ValueObjectConverters.NullableAppointmentProposal.ConvertFromProvider(json));

    private static string Write(AppointmentProposal proposal) =>
        Assert.IsType<string>(ValueObjectConverters.NullableAppointmentProposal.ConvertToProvider(proposal));
}
