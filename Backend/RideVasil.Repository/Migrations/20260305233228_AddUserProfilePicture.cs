using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RideVasil.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class AddUserProfilePicture : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ProfilePictureUrl",
                table: "Users",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Rides_DriverId",
                table: "Rides",
                column: "DriverId");

            migrationBuilder.CreateIndex(
                name: "IX_Rides_FromCityId",
                table: "Rides",
                column: "FromCityId");

            migrationBuilder.CreateIndex(
                name: "IX_Rides_ToCityId",
                table: "Rides",
                column: "ToCityId");

            migrationBuilder.CreateIndex(
                name: "IX_RideRequests_PassengerId",
                table: "RideRequests",
                column: "PassengerId");

            migrationBuilder.CreateIndex(
                name: "IX_RideRequests_RideId",
                table: "RideRequests",
                column: "RideId");

            migrationBuilder.AddForeignKey(
                name: "FK_RideRequests_Rides_RideId",
                table: "RideRequests",
                column: "RideId",
                principalTable: "Rides",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RideRequests_Users_PassengerId",
                table: "RideRequests",
                column: "PassengerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Rides_Cities_FromCityId",
                table: "Rides",
                column: "FromCityId",
                principalTable: "Cities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Rides_Cities_ToCityId",
                table: "Rides",
                column: "ToCityId",
                principalTable: "Cities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Rides_Users_DriverId",
                table: "Rides",
                column: "DriverId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RideRequests_Rides_RideId",
                table: "RideRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_RideRequests_Users_PassengerId",
                table: "RideRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_Rides_Cities_FromCityId",
                table: "Rides");

            migrationBuilder.DropForeignKey(
                name: "FK_Rides_Cities_ToCityId",
                table: "Rides");

            migrationBuilder.DropForeignKey(
                name: "FK_Rides_Users_DriverId",
                table: "Rides");

            migrationBuilder.DropIndex(
                name: "IX_Rides_DriverId",
                table: "Rides");

            migrationBuilder.DropIndex(
                name: "IX_Rides_FromCityId",
                table: "Rides");

            migrationBuilder.DropIndex(
                name: "IX_Rides_ToCityId",
                table: "Rides");

            migrationBuilder.DropIndex(
                name: "IX_RideRequests_PassengerId",
                table: "RideRequests");

            migrationBuilder.DropIndex(
                name: "IX_RideRequests_RideId",
                table: "RideRequests");

            migrationBuilder.DropColumn(
                name: "ProfilePictureUrl",
                table: "Users");
        }
    }
}
