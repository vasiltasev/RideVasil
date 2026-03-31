using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RideVasil.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class AddRideRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_RideRequestes",
                table: "RideRequestes");

            migrationBuilder.RenameTable(
                name: "RideRequestes",
                newName: "RideRequests");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RideRequests",
                table: "RideRequests",
                column: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_RideRequests",
                table: "RideRequests");

            migrationBuilder.RenameTable(
                name: "RideRequests",
                newName: "RideRequestes");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RideRequestes",
                table: "RideRequestes",
                column: "Id");
        }
    }
}
