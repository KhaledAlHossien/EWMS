using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Study_External_Project_Manager : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExternalManagerName",
                table: "StudyStartOrders",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalManagerParty",
                table: "StudyStartOrders",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalManagerName",
                table: "StudyProjects",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalManagerParty",
                table: "StudyProjects",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExternalManagerName",
                table: "StudyStartOrders");

            migrationBuilder.DropColumn(
                name: "ExternalManagerParty",
                table: "StudyStartOrders");

            migrationBuilder.DropColumn(
                name: "ExternalManagerName",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "ExternalManagerParty",
                table: "StudyProjects");
        }
    }
}
