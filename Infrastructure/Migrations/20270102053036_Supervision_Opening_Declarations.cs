using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Supervision_Opening_Declarations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "OpenedInOrder",
                table: "SupervisionTenderSessions",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PricesVerified",
                table: "SupervisionTenderSessions",
                type: "bit",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OpenedInOrder",
                table: "SupervisionTenderSessions");

            migrationBuilder.DropColumn(
                name: "PricesVerified",
                table: "SupervisionTenderSessions");
        }
    }
}
