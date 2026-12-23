using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexStore.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryStockReservations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "StockQuantity",
                table: "Products",
                type: "int",
                nullable: false,
                // Preserve availability for pre-existing catalog entries during rollout.
                defaultValue: 100);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StockReservationExpiresAt",
                table: "OrderHeaders",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StockReservationStatus",
                table: "OrderHeaders",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "None");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StockQuantity",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "StockReservationExpiresAt",
                table: "OrderHeaders");

            migrationBuilder.DropColumn(
                name: "StockReservationStatus",
                table: "OrderHeaders");
        }
    }
}
