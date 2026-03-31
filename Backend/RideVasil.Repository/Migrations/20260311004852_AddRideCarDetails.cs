using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RideVasil.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class AddRideCarDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CarColor",
                table: "Rides",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CarMake",
                table: "Rides",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CarModel",
                table: "Rides",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CarYear",
                table: "Rides",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "LicensePlate",
                table: "Rides",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CarColor",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "CarMake",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "CarModel",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "CarYear",
                table: "Rides");

            migrationBuilder.DropColumn(
                name: "LicensePlate",
                table: "Rides");
        }
    }
}
