using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalManagement.Infrastructure.Persistence.Migrations;

public partial class StructureAppointmentClinicalInputs : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        RequireEmptyRequests(migrationBuilder);

        migrationBuilder.DropColumn(name: "VisitDetails_ReasonForVisit", table: "AppointmentRequests");
        migrationBuilder.DropColumn(name: "VisitDetails_Symptoms", table: "AppointmentRequests");
        migrationBuilder.DropColumn(name: "ClinicalContext_MedicalHistory", table: "AppointmentRequests");
        migrationBuilder.DropColumn(name: "ClinicalContext_CurrentMedications", table: "AppointmentRequests");
        migrationBuilder.DropColumn(name: "ClinicalContext_Allergies", table: "AppointmentRequests");

        migrationBuilder.AddColumn<string>(name: "VisitDetails_StructuredSelections", table: "AppointmentRequests",
            type: "jsonb", nullable: false);
        migrationBuilder.AddColumn<string>(name: "ClinicalContext_StructuredSelections", table: "AppointmentRequests",
            type: "jsonb", nullable: false);
        migrationBuilder.AddColumn<string>(name: "ClinicalContext_PregnancyStatus", table: "AppointmentRequests",
            type: "character varying(50)", maxLength: 50, nullable: true);

        migrationBuilder.CreateTable(
            name: "AppointmentClinicalCatalogueItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                CanonicalName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                NormalizedCanonicalName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                DisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                SortOrder = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_AppointmentClinicalCatalogueItems", item => item.Id));

        migrationBuilder.CreateIndex(
            name: "IX_AppointmentClinicalCatalogueItems_Category_CanonicalName",
            table: "AppointmentClinicalCatalogueItems",
            columns: new[] { "Category", "NormalizedCanonicalName" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AppointmentClinicalCatalogueItems_SearchOrder",
            table: "AppointmentClinicalCatalogueItems",
            columns: new[] { "Category", "IsActive", "SortOrder", "DisplayName", "Id" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        RequireEmptyRequests(migrationBuilder);

        migrationBuilder.DropColumn(name: "VisitDetails_StructuredSelections", table: "AppointmentRequests");
        migrationBuilder.DropColumn(name: "ClinicalContext_StructuredSelections", table: "AppointmentRequests");
        migrationBuilder.DropColumn(name: "ClinicalContext_PregnancyStatus", table: "AppointmentRequests");

        migrationBuilder.AddColumn<string>(name: "VisitDetails_ReasonForVisit", table: "AppointmentRequests",
            type: "character varying(500)", maxLength: 500, nullable: false);
        migrationBuilder.AddColumn<string>(name: "VisitDetails_Symptoms", table: "AppointmentRequests",
            type: "character varying(2000)", maxLength: 2000, nullable: false);
        migrationBuilder.AddColumn<string>(name: "ClinicalContext_MedicalHistory", table: "AppointmentRequests",
            type: "character varying(2000)", maxLength: 2000, nullable: true);
        migrationBuilder.AddColumn<string>(name: "ClinicalContext_CurrentMedications", table: "AppointmentRequests",
            type: "character varying(2000)", maxLength: 2000, nullable: true);
        migrationBuilder.AddColumn<string>(name: "ClinicalContext_Allergies", table: "AppointmentRequests",
            type: "character varying(1000)", maxLength: 1000, nullable: true);

        migrationBuilder.DropTable(name: "AppointmentClinicalCatalogueItems");
    }

    private static void RequireEmptyRequests(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            LOCK TABLE "AppointmentRequests" IN ACCESS EXCLUSIVE MODE;
            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM "AppointmentRequests") THEN
                    RAISE EXCEPTION 'AppointmentRequests must be empty for this schema change.';
                END IF;
            END;
            $$;
            """);
    }
}
