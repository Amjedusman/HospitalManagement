using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConfirmAppointmentProposal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                LOCK TABLE "Appointments" IN SHARE MODE;

                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM "Appointments"
                        WHERE "AppointmentRequestId" IS NOT NULL
                        GROUP BY "AppointmentRequestId"
                        HAVING COUNT(*) > 1
                    ) THEN
                        RAISE EXCEPTION 'Duplicate appointment request links require review before ConfirmAppointmentProposal can be applied.';
                    END IF;
                END;
                $$;
                """);

            migrationBuilder.DropIndex(
                name: "IX_Appointments_AppointmentRequestId",
                table: "Appointments");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "AnotherSlotRequestedAt",
                table: "AppointmentRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_AppointmentRequestId",
                table: "Appointments",
                column: "AppointmentRequestId",
                unique: true,
                filter: "\"AppointmentRequestId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Appointments_AppointmentRequestId",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "AnotherSlotRequestedAt",
                table: "AppointmentRequests");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_AppointmentRequestId",
                table: "Appointments",
                column: "AppointmentRequestId");
        }
    }
}
