using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    /// <summary>
    /// طلب الواجهة وقرارات المستخدم 2026-12-20:
    /// 1) حذف «الميزانية المخصصة» من التكليف (StudyAssignments.AllocatedBudget) — Down يعيد العمود فارغاً.
    /// 2) StudyStartOrders.ProjectName: اسم المشروع الذي يُنشأ به تلقائياً عند اعتماد أمر البدء.
    /// 3) إصدارات المشروع المسلَّم (StudyProjects.Version = 1 للموجود، StudyProjectRevisions) وتعديلات تواريخ النهاية (StudyEndDateChanges).
    /// 4) علامات تذكيرات المشروع: اقتراب النهاية (14 ثم 3 أيام) وبلوغ الإنجاز 80%.
    /// 5) وصف UploadStudyExecutionSchedule: ملف XML صار إلزامياً كالـ PDF. صلاحية ReopenStudyProject يضيفها الـ seeder للمدير العام وحده.
    /// </summary>
    public partial class Study_Project_Versions_End_Dates : Migration
    {
        private const string NewUpload = "رفع الجدول الزمني لتنفيذ مشروع (ملف PDF وملف XML من Primavera P6 أو MS Project، كلاهما إلزامي) بعد اعتماد ضبط الجودة وتأكيد الخطوة لتبدأ تواقيع اعتماده ثم الطباعة والأرشفة (مشاريع فرعه — للتخطيط وإدارة المشاريع)";
        private const string OldUpload = "رفع الجدول الزمني لتنفيذ مشروع (ملف PDF، وملف XML اختياري من Primavera P6 أو MS Project للعرض التفاعلي) بعد اعتماد ضبط الجودة وتأكيد الخطوة لتبدأ تواقيع اعتماده ثم الطباعة والأرشفة (مشاريع فرعه — للتخطيط وإدارة المشاريع)";

        private static string Describe(string text) =>
            $"UPDATE [Permissions] SET [Description] = N'{text.Replace("'", "''")}' WHERE [Name] = N'UploadStudyExecutionSchedule';";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AllocatedBudget",
                table: "StudyAssignments");

            migrationBuilder.AddColumn<string>(
                name: "ProjectName",
                table: "StudyStartOrders",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EndIn14NotifiedAt",
                table: "StudyProjects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EndIn3NotifiedAt",
                table: "StudyProjects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "Progress80NotifiedAt",
                table: "StudyProjects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "StudyProjects",
                type: "int",
                nullable: false,
                defaultValue: 1);   // المشاريع الموجودة إصدارها الأول

            migrationBuilder.CreateTable(
                name: "StudyEndDateChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    EntityType = table.Column<int>(type: "int", nullable: false),
                    EntityId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    OldEndDate = table.Column<DateTime>(type: "date", nullable: true),
                    NewEndDate = table.Column<DateTime>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ChangedByUserId = table.Column<int>(type: "int", nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyEndDateChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyEndDateChanges_StudyProjects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "StudyProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StudyEndDateChanges_Users_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudyProjectRevisions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ReopenedByUserId = table.Column<int>(type: "int", nullable: false),
                    ReopenedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PreviousPlannedEndDate = table.Column<DateTime>(type: "date", nullable: false),
                    PreviousActualEndDate = table.Column<DateTime>(type: "date", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyProjectRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyProjectRevisions_StudyProjects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "StudyProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StudyProjectRevisions_Users_ReopenedByUserId",
                        column: x => x.ReopenedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudyEndDateChanges_ChangedByUserId",
                table: "StudyEndDateChanges",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyEndDateChanges_ProjectId_EntityType_EntityId",
                table: "StudyEndDateChanges",
                columns: new[] { "ProjectId", "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyProjectRevisions_ProjectId_Version",
                table: "StudyProjectRevisions",
                columns: new[] { "ProjectId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyProjectRevisions_ReopenedByUserId",
                table: "StudyProjectRevisions",
                column: "ReopenedByUserId");
            migrationBuilder.Sql(Describe(NewUpload));
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(Describe(OldUpload));

            migrationBuilder.DropTable(
                name: "StudyEndDateChanges");

            migrationBuilder.DropTable(
                name: "StudyProjectRevisions");

            migrationBuilder.DropColumn(
                name: "ProjectName",
                table: "StudyStartOrders");

            migrationBuilder.DropColumn(
                name: "EndIn14NotifiedAt",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "EndIn3NotifiedAt",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "Progress80NotifiedAt",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "StudyProjects");

            migrationBuilder.AddColumn<decimal>(
                name: "AllocatedBudget",
                table: "StudyAssignments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);
        }
    }
}
