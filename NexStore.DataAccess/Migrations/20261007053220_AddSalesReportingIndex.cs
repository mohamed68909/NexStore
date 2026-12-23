using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexStore.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddSalesReportingIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_OrderHeaders_PaymentStatus_OrderDate",
                table: "OrderHeaders",
                columns: new[] { "PaymentStatus", "OrderDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OrderHeaders_PaymentStatus_OrderDate",
                table: "OrderHeaders");
        }
    }
}
