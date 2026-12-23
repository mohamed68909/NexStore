using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexStore.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderStatusEmailNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LastStatusNotificationSentFor",
                table: "OrderHeaders",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PaymentConfirmationEmailSentAt",
                table: "OrderHeaders",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastStatusNotificationSentFor",
                table: "OrderHeaders");

            migrationBuilder.DropColumn(
                name: "PaymentConfirmationEmailSentAt",
                table: "OrderHeaders");
        }
    }
}
