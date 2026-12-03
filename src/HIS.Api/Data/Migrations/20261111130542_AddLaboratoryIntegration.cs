using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HIS.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLaboratoryIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LaboratoryTests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    LoincCode = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LaboratoryTests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ServiceAccounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    ApiKeyHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceAccounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LaboratoryOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    MedicalRecordId = table.Column<int>(type: "INTEGER", nullable: false),
                    LaboratoryTestId = table.Column<Guid>(type: "TEXT", nullable: false),
                    OrderedByMedicalWorkerId = table.Column<int>(type: "INTEGER", nullable: false),
                    OrderedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TestCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    TestNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LaboratoryOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LaboratoryOrders_LaboratoryTests_LaboratoryTestId",
                        column: x => x.LaboratoryTestId,
                        principalTable: "LaboratoryTests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LaboratoryOrders_MedicalRecords_MedicalRecordId",
                        column: x => x.MedicalRecordId,
                        principalTable: "MedicalRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LaboratoryOrders_MedicalWorkers_OrderedByMedicalWorkerId",
                        column: x => x.OrderedByMedicalWorkerId,
                        principalTable: "MedicalWorkers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ServiceRefreshTokens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ServiceAccountId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TokenHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceRefreshTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceRefreshTokens_ServiceAccounts_ServiceAccountId",
                        column: x => x.ServiceAccountId,
                        principalTable: "ServiceAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LaboratoryResults",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    LaboratoryOrderId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ServiceAccountId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Value = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LaboratoryResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LaboratoryResults_LaboratoryOrders_LaboratoryOrderId",
                        column: x => x.LaboratoryOrderId,
                        principalTable: "LaboratoryOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LaboratoryResults_ServiceAccounts_ServiceAccountId",
                        column: x => x.ServiceAccountId,
                        principalTable: "ServiceAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LaboratoryOrders_LaboratoryTestId",
                table: "LaboratoryOrders",
                column: "LaboratoryTestId");

            migrationBuilder.CreateIndex(
                name: "IX_LaboratoryOrders_MedicalRecordId",
                table: "LaboratoryOrders",
                column: "MedicalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_LaboratoryOrders_OrderedByMedicalWorkerId",
                table: "LaboratoryOrders",
                column: "OrderedByMedicalWorkerId");

            migrationBuilder.CreateIndex(
                name: "IX_LaboratoryResults_LaboratoryOrderId",
                table: "LaboratoryResults",
                column: "LaboratoryOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LaboratoryResults_ServiceAccountId",
                table: "LaboratoryResults",
                column: "ServiceAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_LaboratoryTests_LoincCode",
                table: "LaboratoryTests",
                column: "LoincCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LaboratoryTests_Name",
                table: "LaboratoryTests",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceAccounts_ApiKeyHash",
                table: "ServiceAccounts",
                column: "ApiKeyHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceAccounts_Name",
                table: "ServiceAccounts",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRefreshTokens_ServiceAccountId",
                table: "ServiceRefreshTokens",
                column: "ServiceAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRefreshTokens_TokenHash",
                table: "ServiceRefreshTokens",
                column: "TokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LaboratoryResults");

            migrationBuilder.DropTable(
                name: "ServiceRefreshTokens");

            migrationBuilder.DropTable(
                name: "LaboratoryOrders");

            migrationBuilder.DropTable(
                name: "ServiceAccounts");

            migrationBuilder.DropTable(
                name: "LaboratoryTests");
        }
    }
}
