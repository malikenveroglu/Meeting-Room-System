using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeetingRoomSystem.Modules.Booking.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingChangeRequest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ChangeDueAt",
                schema: "Booking",
                table: "Bookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ChangeEndTime",
                schema: "Booking",
                table: "Bookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ChangePrice",
                schema: "Booking",
                table: "Bookings",
                type: "decimal(10,2)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ChangeRequestedAt",
                schema: "Booking",
                table: "Bookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ChangeRoomId",
                schema: "Booking",
                table: "Bookings",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ChangeRoomName",
                schema: "Booking",
                table: "Bookings",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ChangeStartTime",
                schema: "Booking",
                table: "Bookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ChangeStatus",
                schema: "Booking",
                table: "Bookings",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChangeDueAt",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "ChangeEndTime",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "ChangePrice",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "ChangeRequestedAt",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "ChangeRoomId",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "ChangeRoomName",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "ChangeStartTime",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "ChangeStatus",
                schema: "Booking",
                table: "Bookings");
        }
    }
}
