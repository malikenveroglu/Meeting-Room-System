using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeetingRoomSystem.Modules.Booking.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriptionFreeze : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FreezeCount",
                schema: "Booking",
                table: "Bookings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "FrozenAt",
                schema: "Booking",
                table: "Bookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FrozenRemainingDays",
                schema: "Booking",
                table: "Bookings",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FreezeCount",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "FrozenAt",
                schema: "Booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "FrozenRemainingDays",
                schema: "Booking",
                table: "Bookings");
        }
    }
}
