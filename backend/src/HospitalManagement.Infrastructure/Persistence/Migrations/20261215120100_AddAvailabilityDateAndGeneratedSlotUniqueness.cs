using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalManagement.Infrastructure.Persistence.Migrations;

public partial class AddAvailabilityDateAndGeneratedSlotUniqueness : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>("Date", "Availability", type: "date", nullable: true);
        migrationBuilder.Sql("""UPDATE "Availability" SET "Date" = ("Start" AT TIME ZONE 'UTC')::date""");
        migrationBuilder.AlterColumn<DateOnly>("Date", "Availability", type: "date", nullable: false,
            oldClrType: typeof(DateOnly), oldType: "date", oldNullable: true);
        migrationBuilder.AddColumn<bool>("IsSeeded", "Availability", type: "boolean", nullable: true);
        migrationBuilder.Sql("""UPDATE "Availability" SET "IsSeeded" = false""");
        migrationBuilder.AlterColumn<bool>("IsSeeded", "Availability", type: "boolean", nullable: false,
            oldClrType: typeof(bool), oldType: "boolean", oldNullable: true);
        migrationBuilder.CreateIndex("UX_Availability_SeededSlot", "Availability",
            new[] { "FacilityId", "ResourceType", "ResourceId", "Start", "End" },
            unique: true, filter: "\"IsSeeded\"");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex("UX_Availability_SeededSlot", "Availability");
        migrationBuilder.DropColumn("IsSeeded", "Availability");
        migrationBuilder.DropColumn("Date", "Availability");
    }
}
