using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalManagement.Infrastructure.Persistence.Migrations;

public partial class AddSchedulingFoundation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>("TimeZoneId", "Facilities", type: "character varying(128)", maxLength: 128, nullable: true);
        migrationBuilder.AddColumn<Guid>("FacilityId", "Availability", type: "uuid", nullable: true);
        migrationBuilder.AddColumn<Guid>("NurseId", "Appointments", type: "uuid", nullable: true);

        migrationBuilder.CreateTable(
            name: "FacilityWeeklyHours",
            columns: table => new
            {
                FacilityId = table.Column<Guid>(type: "uuid", nullable: false),
                Day = table.Column<int>(type: "integer", nullable: false),
                StartMinute = table.Column<int>(type: "integer", nullable: false),
                EndMinute = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FacilityWeeklyHours", row => new { row.FacilityId, row.Day, row.StartMinute });
                table.ForeignKey(
                    name: "FK_FacilityWeeklyHours_Facilities_FacilityId",
                    column: row => row.FacilityId,
                    principalTable: "Facilities",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.CheckConstraint("CK_FacilityWeeklyHours_Day", "\"Day\" BETWEEN 0 AND 6");
                table.CheckConstraint("CK_FacilityWeeklyHours_Interval", "\"StartMinute\" >= 0 AND \"EndMinute\" <= 1440 AND \"StartMinute\" < \"EndMinute\"");
            });

        migrationBuilder.CreateTable(
            name: "FacilityHoursOverrides",
            columns: table => new
            {
                FacilityId = table.Column<Guid>(type: "uuid", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FacilityHoursOverrides", row => new { row.FacilityId, row.Date });
                table.ForeignKey(
                    name: "FK_FacilityHoursOverrides_Facilities_FacilityId",
                    column: row => row.FacilityId,
                    principalTable: "Facilities",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "FacilityOverrideHours",
            columns: table => new
            {
                FacilityId = table.Column<Guid>(type: "uuid", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                StartMinute = table.Column<int>(type: "integer", nullable: false),
                EndMinute = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FacilityOverrideHours", row => new { row.FacilityId, row.Date, row.StartMinute });
                table.ForeignKey(
                    name: "FK_FacilityOverrideHours_FacilityHoursOverrides_FacilityId_Date",
                    columns: row => new { row.FacilityId, row.Date },
                    principalTable: "FacilityHoursOverrides",
                    principalColumns: new[] { "FacilityId", "Date" },
                    onDelete: ReferentialAction.Cascade);
                table.CheckConstraint("CK_FacilityOverrideHours_Interval", "\"StartMinute\" >= 0 AND \"EndMinute\" <= 1440 AND \"StartMinute\" < \"EndMinute\"");
            });

        migrationBuilder.CreateTable(
            name: "FacilityVisitTypes",
            columns: table => new
            {
                FacilityId = table.Column<Guid>(type: "uuid", nullable: false),
                VisitType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FacilityVisitTypes", row => new { row.FacilityId, row.VisitType });
                table.ForeignKey(
                    name: "FK_FacilityVisitTypes_Facilities_FacilityId",
                    column: row => row.FacilityId,
                    principalTable: "Facilities",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "DoctorFacilityAssignments",
            columns: table => new
            {
                FacilityId = table.Column<Guid>(type: "uuid", nullable: false),
                DoctorId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DoctorFacilityAssignments", row => new { row.FacilityId, row.DoctorId });
                table.ForeignKey(
                    name: "FK_DoctorFacilityAssignments_Facilities_FacilityId",
                    column: row => row.FacilityId,
                    principalTable: "Facilities",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_DoctorFacilityAssignments_Doctors_DoctorId",
                    column: row => row.DoctorId,
                    principalTable: "Doctors",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "NurseFacilityAssignments",
            columns: table => new
            {
                FacilityId = table.Column<Guid>(type: "uuid", nullable: false),
                NurseId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_NurseFacilityAssignments", row => new { row.FacilityId, row.NurseId });
                table.ForeignKey(
                    name: "FK_NurseFacilityAssignments_Facilities_FacilityId",
                    column: row => row.FacilityId,
                    principalTable: "Facilities",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_NurseFacilityAssignments_Nurses_NurseId",
                    column: row => row.NurseId,
                    principalTable: "Nurses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_DoctorFacilityAssignments_DoctorId", "DoctorFacilityAssignments", "DoctorId");
        migrationBuilder.CreateIndex("IX_NurseFacilityAssignments_NurseId", "NurseFacilityAssignments", "NurseId");
        migrationBuilder.CreateIndex("IX_Availability_Facility_Resource_Interval", "Availability",
            new[] { "FacilityId", "ResourceType", "ResourceId", "Start", "End" });
        migrationBuilder.CreateIndex("IX_Appointments_NurseId_Status", "Appointments", new[] { "NurseId", "Status" });
        migrationBuilder.CreateIndex("IX_Appointments_RoomId_Status", "Appointments", new[] { "RoomId", "Status" });
        migrationBuilder.AddForeignKey("FK_Availability_Facilities_FacilityId", "Availability", "FacilityId",
            "Facilities", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey("FK_Availability_Facilities_FacilityId", "Availability");
        migrationBuilder.DropIndex("IX_Availability_Facility_Resource_Interval", "Availability");
        migrationBuilder.DropIndex("IX_Appointments_NurseId_Status", "Appointments");
        migrationBuilder.DropIndex("IX_Appointments_RoomId_Status", "Appointments");
        migrationBuilder.DropTable("NurseFacilityAssignments");
        migrationBuilder.DropTable("DoctorFacilityAssignments");
        migrationBuilder.DropTable("FacilityVisitTypes");
        migrationBuilder.DropTable("FacilityOverrideHours");
        migrationBuilder.DropTable("FacilityHoursOverrides");
        migrationBuilder.DropTable("FacilityWeeklyHours");
        migrationBuilder.DropColumn("TimeZoneId", "Facilities");
        migrationBuilder.DropColumn("FacilityId", "Availability");
        migrationBuilder.DropColumn("NurseId", "Appointments");
    }
}
