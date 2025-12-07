using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingOrderAndDetail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BookingOrders_UserId",
                table: "BookingOrders");

            migrationBuilder.DropIndex(
                name: "IX_BookingDetails_BookingOrderId",
                table: "BookingDetails");

            migrationBuilder.DropIndex(
                name: "IX_BookingDetails_RoomId",
                table: "BookingDetails");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "BookingOrders",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "OrderCode",
                table: "BookingOrders",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAt",
                table: "BookingOrders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ConfirmedAt",
                table: "BookingOrders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalPrice",
                table: "BookingOrders",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "BookingDetails",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "NumberOfNights",
                table: "BookingDetails",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "BookingDetails",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalPrice",
                table: "BookingDetails",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "BookingDetails",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookingOrders_CreatedAt",
                table: "BookingOrders",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_BookingOrders_OrderCode",
                table: "BookingOrders",
                column: "OrderCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookingOrders_UserId_Status",
                table: "BookingOrders",
                columns: new[] { "UserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_BookingDetails_BookingOrderId_Status",
                table: "BookingDetails",
                columns: new[] { "BookingOrderId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_BookingDetails_RoomId_CheckIn_CheckOut",
                table: "BookingDetails",
                columns: new[] { "RoomId", "CheckIn", "CheckOut" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BookingOrders_CreatedAt",
                table: "BookingOrders");

            migrationBuilder.DropIndex(
                name: "IX_BookingOrders_OrderCode",
                table: "BookingOrders");

            migrationBuilder.DropIndex(
                name: "IX_BookingOrders_UserId_Status",
                table: "BookingOrders");

            migrationBuilder.DropIndex(
                name: "IX_BookingDetails_BookingOrderId_Status",
                table: "BookingDetails");

            migrationBuilder.DropIndex(
                name: "IX_BookingDetails_RoomId_CheckIn_CheckOut",
                table: "BookingDetails");

            migrationBuilder.DropColumn(
                name: "CancelledAt",
                table: "BookingOrders");

            migrationBuilder.DropColumn(
                name: "ConfirmedAt",
                table: "BookingOrders");

            migrationBuilder.DropColumn(
                name: "TotalPrice",
                table: "BookingOrders");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "BookingDetails");

            migrationBuilder.DropColumn(
                name: "NumberOfNights",
                table: "BookingDetails");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "BookingDetails");

            migrationBuilder.DropColumn(
                name: "TotalPrice",
                table: "BookingDetails");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "BookingDetails");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "BookingOrders",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "OrderCode",
                table: "BookingOrders",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateIndex(
                name: "IX_BookingOrders_UserId",
                table: "BookingOrders",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingDetails_BookingOrderId",
                table: "BookingDetails",
                column: "BookingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingDetails_RoomId",
                table: "BookingDetails",
                column: "RoomId");
        }
    }
}
