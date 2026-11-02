using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RideVasil.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class AddRideAlerts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RideAlerts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromCityId = table.Column<int>(type: "integer", nullable: false),
                    ToCityId = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RideAlerts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RideAlerts_Cities_FromCityId",
                        column: x => x.FromCityId,
                        principalTable: "Cities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RideAlerts_Cities_ToCityId",
                        column: x => x.ToCityId,
                        principalTable: "Cities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RideAlerts_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RideAlerts_FromCityId_ToCityId",
                table: "RideAlerts",
                columns: new[] { "FromCityId", "ToCityId" });

            migrationBuilder.CreateIndex(
                name: "IX_RideAlerts_ToCityId",
                table: "RideAlerts",
                column: "ToCityId");

            migrationBuilder.CreateIndex(
                name: "IX_RideAlerts_UserId_FromCityId_ToCityId_Date",
                table: "RideAlerts",
                columns: new[] { "UserId", "FromCityId", "ToCityId", "Date" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RideAlerts");
        }
    }
}
