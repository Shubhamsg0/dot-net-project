using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventProject.Backend.Migrations
{
    /// <inheritdoc />
    public partial class UpdateEventApplicationFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Price",
                table: "EventApplications",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ServiceCategory",
                table: "EventApplications",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Price",
                table: "EventApplications");

            migrationBuilder.DropColumn(
                name: "ServiceCategory",
                table: "EventApplications");
        }
    }
}
