using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Study_Start_Order_Staff_Counts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StartOrderStaff",
                columns: table => new
                {
                    StartOrderId = table.Column<int>(type: "int", nullable: false),
                    DisciplineId = table.Column<int>(type: "int", nullable: false),
                    StaffCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StartOrderStaff", x => new { x.StartOrderId, x.DisciplineId });
                    table.CheckConstraint("CK_StartOrderStaff_Count", "[StaffCount] >= 0");
                    table.ForeignKey(
                        name: "FK_StartOrderStaff_EngineeringDisciplines_DisciplineId",
                        column: x => x.DisciplineId,
                        principalTable: "EngineeringDisciplines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StartOrderStaff_StudyStartOrders_StartOrderId",
                        column: x => x.StartOrderId,
                        principalTable: "StudyStartOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StartOrderStaff_DisciplineId",
                table: "StartOrderStaff",
                column: "DisciplineId");

            // نقل البيانات قبل حذف الجدول القديم: عدد مهندسي كل أمر من كل اختصاص (الأسماء لا تُنقل — قرار المستخدم 2026-12-15)
            migrationBuilder.Sql(@"
INSERT INTO StartOrderStaff (StartOrderId, DisciplineId, StaffCount)
SELECT StartOrderId, DisciplineId, COUNT(*) FROM StartOrderEngineers GROUP BY StartOrderId, DisciplineId;");

            migrationBuilder.DropTable(
                name: "StartOrderEngineers");
        }

        /// <inheritdoc />
        // التراجع يعيد جدول المهندسين فارغاً: الأسماء لا تُسترجع من الأعداد، وتُفقد أعداد الكوادر
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StartOrderStaff");

            migrationBuilder.CreateTable(
                name: "StartOrderEngineers",
                columns: table => new
                {
                    StartOrderId = table.Column<int>(type: "int", nullable: false),
                    EngineerUserId = table.Column<int>(type: "int", nullable: false),
                    DisciplineId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StartOrderEngineers", x => new { x.StartOrderId, x.EngineerUserId });
                    table.ForeignKey(
                        name: "FK_StartOrderEngineers_EngineeringDisciplines_DisciplineId",
                        column: x => x.DisciplineId,
                        principalTable: "EngineeringDisciplines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StartOrderEngineers_StudyStartOrders_StartOrderId",
                        column: x => x.StartOrderId,
                        principalTable: "StudyStartOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StartOrderEngineers_Users_EngineerUserId",
                        column: x => x.EngineerUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StartOrderEngineers_DisciplineId",
                table: "StartOrderEngineers",
                column: "DisciplineId");

            migrationBuilder.CreateIndex(
                name: "IX_StartOrderEngineers_EngineerUserId",
                table: "StartOrderEngineers",
                column: "EngineerUserId");
        }
    }
}
