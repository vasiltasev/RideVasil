using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RideVasil.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class FixRatingsIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AverageRating",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ToatalRatings",
                table: "Users");

            // Ratings had no foreign keys, so ratings of deleted rides/users were left behind.
            // Remove them first, otherwise the foreign keys below cannot be created.
            migrationBuilder.Sql(@"
                DELETE FROM ""Ratings"" r
                WHERE NOT EXISTS (SELECT 1 FROM ""Rides"" ri WHERE ri.""Id"" = r.""RideId"")
                   OR NOT EXISTS (SELECT 1 FROM ""Users"" u WHERE u.""Id"" = r.""FromUserId"")
                   OR NOT EXISTS (SELECT 1 FROM ""Users"" u WHERE u.""Id"" = r.""ToUserId"");");

            migrationBuilder.CreateIndex(
                name: "IX_Ratings_FromUserId",
                table: "Ratings",
                column: "FromUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Ratings_RideId",
                table: "Ratings",
                column: "RideId");

            migrationBuilder.CreateIndex(
                name: "IX_Ratings_ToUserId",
                table: "Ratings",
                column: "ToUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Ratings_Rides_RideId",
                table: "Ratings",
                column: "RideId",
                principalTable: "Rides",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Ratings_Users_FromUserId",
                table: "Ratings",
                column: "FromUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Ratings_Users_ToUserId",
                table: "Ratings",
                column: "ToUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Ratings_Rides_RideId",
                table: "Ratings");

            migrationBuilder.DropForeignKey(
                name: "FK_Ratings_Users_FromUserId",
                table: "Ratings");

            migrationBuilder.DropForeignKey(
                name: "FK_Ratings_Users_ToUserId",
                table: "Ratings");

            migrationBuilder.DropIndex(
                name: "IX_Ratings_FromUserId",
                table: "Ratings");

            migrationBuilder.DropIndex(
                name: "IX_Ratings_RideId",
                table: "Ratings");

            migrationBuilder.DropIndex(
                name: "IX_Ratings_ToUserId",
                table: "Ratings");

            migrationBuilder.AddColumn<decimal>(
                name: "AverageRating",
                table: "Users",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "ToatalRatings",
                table: "Users",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }
    }
}
