using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeetingRoomSystem.Modules.Rooms.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPricingToRooms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PricePerHour",
                schema: "Rooms",
                table: "Rooms",
                type: "decimal(10,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PricePerMonth",
                schema: "Rooms",
                table: "Rooms",
                type: "decimal(10,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "Tier",
                schema: "Rooms",
                table: "Rooms",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PricePerHour",
                schema: "Rooms",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "PricePerMonth",
                schema: "Rooms",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "Tier",
                schema: "Rooms",
                table: "Rooms");
        }
    }
}
