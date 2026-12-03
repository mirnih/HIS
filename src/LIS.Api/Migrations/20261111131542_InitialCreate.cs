using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LIS.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Configurations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    HisBaseUrl = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    ProtectedApiKey = table.Column<string>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Configurations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PerformedAnalyses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ServiceRequestId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ObservationId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PatientId = table.Column<int>(type: "INTEGER", nullable: false),
                    PatientFullName = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                    PatientBirthDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    PractitionerId = table.Column<int>(type: "INTEGER", nullable: false),
                    PractitionerFullName = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                    LoincCode = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    TestName = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    ResultValue = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    OrderedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SourceServiceRequestJson = table.Column<string>(type: "TEXT", nullable: false),
                    ObservationJson = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PerformedAnalyses", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PerformedAnalyses_ObservationId",
                table: "PerformedAnalyses",
                column: "ObservationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PerformedAnalyses_ServiceRequestId",
                table: "PerformedAnalyses",
                column: "ServiceRequestId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Configurations");

            migrationBuilder.DropTable(
                name: "PerformedAnalyses");
        }
    }
}
