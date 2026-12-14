using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalManagement.Infrastructure.Persistence.Migrations;

public partial class AddProposalGenerationDiagnostic : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<string>("ProposalDiagnostic", "AppointmentRequests",
            type: "character varying(64)", maxLength: 64, nullable: true);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn("ProposalDiagnostic", "AppointmentRequests");
}
