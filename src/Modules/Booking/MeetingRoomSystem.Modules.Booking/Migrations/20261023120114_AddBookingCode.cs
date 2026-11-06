using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeetingRoomSystem.Modules.Booking.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Code",
                schema: "Booking",
                table: "Bookings",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CodeNumber",
                schema: "Booking",
                table: "Bookings",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_Code",
                schema: "Booking",
                table: "Bookings",
                column: "Code",
                unique: true,
                filter: "[Code] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_CodeNumber",
                schema: "Booking",
                table: "Bookings",
                column: "CodeNumber",
                unique: true,
                filter: "[CodeNumber] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Bookings_Code",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_CodeNumber",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "Code",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "CodeNumber",
                schema: "Booking",
                table: "Bookings");
        }
    }
}
