using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Study_Outside_Project_Manager : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExternalManagerParty",
                table: "StudyStartOrders");

            migrationBuilder.DropColumn(
                name: "ExternalManagerParty",
                table: "StudyProjects");

            migrationBuilder.AlterColumn<int>(
                name: "ProjectManagerUserId",
                table: "StudyStartOrders",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "ManagerUserId",
                table: "StudyProjects",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "ProposedExternalManagerName",
                table: "StudyAssignmentResponses",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            // كل الصفوف الحالية لها موظف مدير؛ الاسم الذي كان «للعرض فقط» يُمسح كي يصح القيد (موظف أو اسم، لا الاثنان)
            migrationBuilder.Sql("UPDATE [StudyStartOrders] SET [ExternalManagerName] = NULL WHERE [ProjectManagerUserId] IS NOT NULL;");
            migrationBuilder.Sql("UPDATE [StudyProjects] SET [ExternalManagerName] = NULL WHERE [ManagerUserId] IS NOT NULL;");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudyStartOrders_Manager",
                table: "StudyStartOrders",
                sql: "([ProjectManagerUserId] IS NULL AND [ExternalManagerName] IS NOT NULL) OR ([ProjectManagerUserId] IS NOT NULL AND [ExternalManagerName] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudyProjects_Manager",
                table: "StudyProjects",
                sql: "([ManagerUserId] IS NULL AND [ExternalManagerName] IS NOT NULL) OR ([ManagerUserId] IS NOT NULL AND [ExternalManagerName] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudyAssignmentResponses_ProposedManager",
                table: "StudyAssignmentResponses",
                sql: "[ProposedManagerUserId] IS NULL OR [ProposedExternalManagerName] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StudyStartOrders_Manager",
                table: "StudyStartOrders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StudyProjects_Manager",
                table: "StudyProjects");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StudyAssignmentResponses_ProposedManager",
                table: "StudyAssignmentResponses");

            migrationBuilder.DropColumn(
                name: "ProposedExternalManagerName",
                table: "StudyAssignmentResponses");

            // المدير من خارج النظام لا مكان له في الشكل القديم (موظف إلزامي): يصبح منشئ السجل مديراً ويبقى الاسم للعرض
            migrationBuilder.Sql("UPDATE [StudyStartOrders] SET [ProjectManagerUserId] = [CreatedByUserId] WHERE [ProjectManagerUserId] IS NULL;");
            migrationBuilder.Sql("UPDATE [StudyProjects] SET [ManagerUserId] = [CreatedByUserId] WHERE [ManagerUserId] IS NULL;");

            migrationBuilder.AlterColumn<int>(
                name: "ProjectManagerUserId",
                table: "StudyStartOrders",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalManagerParty",
                table: "StudyStartOrders",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ManagerUserId",
                table: "StudyProjects",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalManagerParty",
                table: "StudyProjects",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }
    }
}
