using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalManagement.Infrastructure.Persistence.Migrations;

public partial class SupportDoctorOptionalAppointments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<Guid>("DoctorId", "Appointments", type: "uuid", nullable: true,
            oldClrType: typeof(Guid), oldType: "uuid");

        migrationBuilder.AddColumn<string>("VisitType", "Appointments",
            type: "character varying(50)", maxLength: 50, nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM "Appointments" WHERE "DoctorId" IS NULL) THEN
                    RAISE EXCEPTION 'Cannot revert doctor-optional scheduling while doctorless appointments exist.';
                END IF;
            END;
            $$;
            """);

        migrationBuilder.AlterColumn<Guid>("DoctorId", "Appointments", type: "uuid", nullable: false,
            oldClrType: typeof(Guid), oldType: "uuid", oldNullable: true);

        migrationBuilder.DropColumn("VisitType", "Appointments");
    }
}
