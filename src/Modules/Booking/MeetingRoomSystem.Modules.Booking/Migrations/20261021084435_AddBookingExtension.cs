using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeetingRoomSystem.Modules.Booking.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingExtension : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ChangeIsExtension",
                schema: "Booking",
                table: "Bookings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ExtensionCount",
                schema: "Booking",
                table: "Bookings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastExtendedAt",
                schema: "Booking",
                table: "Bookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OriginalEndTime",
                schema: "Booking",
                table: "Bookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "OriginalTotalPrice",
                schema: "Booking",
                table: "Bookings",
                type: "decimal(10,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChangeIsExtension",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "ExtensionCount",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "LastExtendedAt",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "OriginalEndTime",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "OriginalTotalPrice",
                schema: "Booking",
                table: "Bookings");
        }
    }
}
