using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalManagement.Infrastructure.Persistence.Migrations;

public partial class RemoveFacilityOperatingHours : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("FacilityOverrideHours");
        migrationBuilder.DropTable("FacilityHoursOverrides");
        migrationBuilder.DropTable("FacilityWeeklyHours");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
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
    }
}
