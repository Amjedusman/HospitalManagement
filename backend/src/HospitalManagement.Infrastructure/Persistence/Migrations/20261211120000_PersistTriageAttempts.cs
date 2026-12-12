using Microsoft.EntityFrameworkCore.Migrations;

namespace HospitalManagement.Infrastructure.Persistence.Migrations;

public partial class PersistTriageAttempts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            LOCK TABLE "TriageAssessments", "TriageDecisionHistory" IN ACCESS EXCLUSIVE MODE;
            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM "TriageAssessments" GROUP BY "AppointmentRequestId" HAVING count(*) > 1) THEN
                    RAISE EXCEPTION 'Resolve duplicate triage assessments before applying PersistTriageAttempts.';
                END IF;
            END;
            $$;
            """);

        migrationBuilder.AddColumn<string>("Attempt", "TriageDecisionHistory", type: "jsonb", nullable: true);
        migrationBuilder.AddColumn<int>("Sequence", "TriageDecisionHistory", type: "integer", nullable: true);
        migrationBuilder.Sql("""
            WITH ordered AS (
                SELECT "Id", row_number() OVER (
                    PARTITION BY "TriageAssessmentId" ORDER BY "RecordedAt", "Id")::integer AS sequence
                FROM "TriageDecisionHistory"
            )
            UPDATE "TriageDecisionHistory" AS history
            SET "Sequence" = ordered.sequence FROM ordered WHERE history."Id" = ordered."Id";
            """);
        migrationBuilder.AlterColumn<int>("Sequence", "TriageDecisionHistory", type: "integer", nullable: false,
            oldClrType: typeof(int), oldType: "integer", oldNullable: true);
        migrationBuilder.AlterColumn<string>("Decision", "TriageDecisionHistory", type: "character varying(50)",
            maxLength: 50, nullable: true, oldClrType: typeof(string), oldType: "character varying(50)", oldMaxLength: 50);
        migrationBuilder.AlterColumn<string>("PredictedDecision", "TriageAssessments", type: "character varying(50)",
            maxLength: 50, nullable: true, oldClrType: typeof(string), oldType: "character varying(50)", oldMaxLength: 50);
        migrationBuilder.AlterColumn<DateTimeOffset>("AssessedAt", "TriageAssessments", type: "timestamp with time zone",
            nullable: true, oldClrType: typeof(DateTimeOffset), oldType: "timestamp with time zone");

        migrationBuilder.DropIndex("IX_TriageAssessments_AppointmentRequestId", "TriageAssessments");
        migrationBuilder.CreateIndex("IX_TriageAssessments_AppointmentRequestId", "TriageAssessments",
            "AppointmentRequestId", unique: true);
        migrationBuilder.DropIndex("IX_TriageDecisionHistory_TriageAssessmentId", "TriageDecisionHistory");
        migrationBuilder.CreateIndex("IX_TriageDecisionHistory_TriageAssessmentId_Sequence", "TriageDecisionHistory",
            new[] { "TriageAssessmentId", "Sequence" }, unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            LOCK TABLE "TriageAssessments", "TriageDecisionHistory" IN ACCESS EXCLUSIVE MODE;
            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM "TriageDecisionHistory" WHERE "Attempt" IS NOT NULL OR "Decision" IS NULL)
                    OR EXISTS (SELECT 1 FROM "TriageAssessments" WHERE "PredictedDecision" IS NULL OR "AssessedAt" IS NULL) THEN
                    RAISE EXCEPTION 'Downgrading would discard recorded triage attempts.';
                END IF;
            END;
            $$;
            """);

        migrationBuilder.DropIndex("IX_TriageDecisionHistory_TriageAssessmentId_Sequence", "TriageDecisionHistory");
        migrationBuilder.CreateIndex("IX_TriageDecisionHistory_TriageAssessmentId", "TriageDecisionHistory", "TriageAssessmentId");
        migrationBuilder.DropIndex("IX_TriageAssessments_AppointmentRequestId", "TriageAssessments");
        migrationBuilder.CreateIndex("IX_TriageAssessments_AppointmentRequestId", "TriageAssessments", "AppointmentRequestId");
        migrationBuilder.DropColumn("Attempt", "TriageDecisionHistory");
        migrationBuilder.DropColumn("Sequence", "TriageDecisionHistory");
        migrationBuilder.AlterColumn<string>("Decision", "TriageDecisionHistory", type: "character varying(50)",
            maxLength: 50, nullable: false, oldClrType: typeof(string), oldType: "character varying(50)", oldMaxLength: 50,
            oldNullable: true);
        migrationBuilder.AlterColumn<string>("PredictedDecision", "TriageAssessments", type: "character varying(50)",
            maxLength: 50, nullable: false, oldClrType: typeof(string), oldType: "character varying(50)", oldMaxLength: 50,
            oldNullable: true);
        migrationBuilder.AlterColumn<DateTimeOffset>("AssessedAt", "TriageAssessments", type: "timestamp with time zone",
            nullable: false, oldClrType: typeof(DateTimeOffset), oldType: "timestamp with time zone", oldNullable: true);
    }
}
