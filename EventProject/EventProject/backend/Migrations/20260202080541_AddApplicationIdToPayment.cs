using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventProject.Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddApplicationIdToPayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ApplicationId",
                table: "Payments",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApplicationId",
                table: "Payments");
        }
    }
}
