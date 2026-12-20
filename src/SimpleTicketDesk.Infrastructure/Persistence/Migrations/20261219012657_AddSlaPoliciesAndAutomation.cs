using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SimpleTicketDesk.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSlaPoliciesAndAutomation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FirstRespondedAt",
                table: "Tickets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FirstResponseDueAt",
                table: "Tickets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSlaBreached",
                table: "Tickets",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResolutionDueAt",
                table: "Tickets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResolvedAt",
                table: "Tickets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SlaBreachedAt",
                table: "Tickets",
                type: "timestamp with time zone",
                nullable: true);

            // Backfill existing tickets with the default SLA targets so Stage 1-3 data participates in Stage 4 automation.
            migrationBuilder.Sql(
                """
                UPDATE "Tickets"
                SET "FirstResponseDueAt" = "CreatedAt" + CASE "Priority"
                        WHEN 'Urgent' THEN INTERVAL '1 hour'
                        WHEN 'High' THEN INTERVAL '4 hours'
                        WHEN 'Medium' THEN INTERVAL '8 hours'
                        ELSE INTERVAL '24 hours'
                    END,
                    "ResolutionDueAt" = "CreatedAt" + CASE "Priority"
                        WHEN 'Urgent' THEN INTERVAL '8 hours'
                        WHEN 'High' THEN INTERVAL '24 hours'
                        WHEN 'Medium' THEN INTERVAL '48 hours'
                        ELSE INTERVAL '72 hours'
                    END
                WHERE "FirstResponseDueAt" IS NULL AND "ResolutionDueAt" IS NULL;

                UPDATE "Tickets"
                SET "ResolvedAt" = "UpdatedAt"
                WHERE "Status" = 'Resolved' AND "ResolvedAt" IS NULL;

                UPDATE "Tickets"
                SET "FirstRespondedAt" = "UpdatedAt"
                WHERE "Status" IN ('InProgress', 'WaitingForCustomer', 'Resolved', 'Closed')
                  AND "FirstRespondedAt" IS NULL;
                """);

            migrationBuilder.CreateTable(
                name: "SlaPolicies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Priority = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FirstResponseHours = table.Column<double>(type: "double precision", nullable: false),
                    ResolutionHours = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SlaPolicies", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "SlaPolicies",
                columns: new[] { "Id", "FirstResponseHours", "Priority", "ResolutionHours" },
                values: new object[,]
                {
                    { 1, 24.0, "Low", 72.0 },
                    { 2, 8.0, "Medium", 48.0 },
                    { 3, 4.0, "High", 24.0 },
                    { 4, 1.0, "Urgent", 8.0 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_Status_IsSlaBreached_ResolutionDueAt",
                table: "Tickets",
                columns: new[] { "Status", "IsSlaBreached", "ResolutionDueAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_Status_ResolvedAt",
                table: "Tickets",
                columns: new[] { "Status", "ResolvedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SlaPolicies_Priority",
                table: "SlaPolicies",
                column: "Priority",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SlaPolicies");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_Status_IsSlaBreached_ResolutionDueAt",
                table: "Tickets");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_Status_ResolvedAt",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "FirstRespondedAt",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "FirstResponseDueAt",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "IsSlaBreached",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "ResolutionDueAt",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "ResolvedAt",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "SlaBreachedAt",
                table: "Tickets");
        }
    }
}
