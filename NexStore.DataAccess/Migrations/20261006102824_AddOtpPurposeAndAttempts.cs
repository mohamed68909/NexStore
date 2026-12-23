using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexStore.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddOtpPurposeAndAttempts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OTPFailedAttempts",
                table: "AspNetUsers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "OTPPurpose",
                table: "AspNetUsers",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OTPFailedAttempts",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "OTPPurpose",
                table: "AspNetUsers");
        }
    }
}
