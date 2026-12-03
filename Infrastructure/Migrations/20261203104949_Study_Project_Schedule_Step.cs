using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// خطوة مخطط التنفيذ الزمني الإلزامية بعد اعتماد ضبط الجودة (قرار المستخدم 2026-12-03):
    /// 1) StudyScheduleFiles (ملف PDF، وملف XML اختياري من P6 أو MS Project، لكل مشروع، في مجلد المرفقات) ومن أكّد الخطوة ومتى على StudyProjects.
    /// 2) QualityPhase = 4 «رُفع مخطط التنفيذ الزمني» للمشاريع المكتملة وما طلبُ إنجازه قيد التوقيع (تجاوزت الخطوة قبل وجودها)؛
    ///    ما اعتمدته الجودة ولم يُطلب إنجازه يبقى 3 وينتظر المخطط.
    /// 3) الصلاحية UploadStudyExecutionSchedule لأدوار التخطيط وإدارة المشاريع (SignStudyAsPlanning / SignStudyAsProjectManagement)
    ///    مع ViewStudyProjects لفتح صفحة المشروع، ونصّ EditStudyProject.
    /// </summary>
    public partial class Study_Project_Schedule_Step : Migration
    {
        private const string EditProjectDescription =
            "تعديل بيانات مشروع، وإحالته إلى ضبط الجودة بعد إغلاق مراحل العمل، وطلب اعتماد إنجازه بعد اعتماد الجودة ورفع مخطط التنفيذ الزمني (مشاريع فرعه)";
        private const string OldEditProjectDescription =
            "تعديل بيانات مشروع، وإحالته إلى ضبط الجودة بعد إغلاق مراحل العمل، وطلب اعتماد إنجازه بعد اعتماد الجودة (مشاريع فرعه)";
        private const string UploadDescription =
            "رفع مخطط التنفيذ الزمني لمشروع (ملف PDF، وملف XML اختياري من Primavera P6 أو MS Project للعرض التفاعلي) بعد اعتماد ضبط الجودة وتأكيد الخطوة ليُطلب الإنجاز (مشاريع فرعه — للتخطيط وإدارة المشاريع)";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ScheduleSubmittedAt",
                table: "StudyProjects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ScheduleSubmittedByUserId",
                table: "StudyProjects",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StudyScheduleFiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Size = table.Column<long>(type: "bigint", nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    UploadedByUserId = table.Column<int>(type: "int", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyScheduleFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyScheduleFiles_StudyProjects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "StudyProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StudyScheduleFiles_Users_UploadedByUserId",
                        column: x => x.UploadedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudyProjects_ScheduleSubmittedByUserId",
                table: "StudyProjects",
                column: "ScheduleSubmittedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyScheduleFiles_ProjectId_Kind",
                table: "StudyScheduleFiles",
                columns: new[] { "ProjectId", "Kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyScheduleFiles_StorageKey",
                table: "StudyScheduleFiles",
                column: "StorageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyScheduleFiles_UploadedByUserId",
                table: "StudyScheduleFiles",
                column: "UploadedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyProjects_Users_ScheduleSubmittedByUserId",
                table: "StudyProjects",
                column: "ScheduleSubmittedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // 2) المكتمل، وما طلبُ إنجازه قيد التوقيع (سطر معلّق بلا رفض)، تجاوزا الخطوة قبل وجودها
            migrationBuilder.Sql("""
                UPDATE p SET p.QualityPhase = 4
                FROM StudyProjects p
                WHERE p.QualityPhase = 3
                  AND (p.Status = 3
                       OR (EXISTS (SELECT 1 FROM StudyApprovals a WHERE a.ProjectId = p.Id AND a.Decision = 1)
                           AND NOT EXISTS (SELECT 1 FROM StudyApprovals a WHERE a.ProjectId = p.Id AND a.Decision = 4)));
                """);

            // 3) الصلاحية الجديدة لأدوار التخطيط وإدارة المشاريع، ومعها رؤية المشاريع لفتح صفحة المشروع
            migrationBuilder.Sql($"""
                IF NOT EXISTS (SELECT 1 FROM Permissions WHERE Name = N'UploadStudyExecutionSchedule')
                    INSERT INTO Permissions (Name, Description) VALUES (N'UploadStudyExecutionSchedule', N'{UploadDescription}');
                INSERT INTO RolePermissions (RoleId, PermissionId)
                SELECT DISTINCT rp.RoleId, t.Id
                FROM RolePermissions rp
                JOIN Permissions s ON s.Id = rp.PermissionId AND s.Name IN (N'SignStudyAsPlanning', N'SignStudyAsProjectManagement')
                CROSS JOIN Permissions t
                WHERE t.Name IN (N'UploadStudyExecutionSchedule', N'ViewStudyProjects')
                  AND NOT EXISTS (SELECT 1 FROM RolePermissions x WHERE x.RoleId = rp.RoleId AND x.PermissionId = t.Id);
                UPDATE Permissions SET Description = N'{EditProjectDescription}' WHERE Name = N'EditStudyProject';
                """);
        }

        /// <summary>
        /// الخطوة 4 تعود 3 (اعتمدته الجودة)، وتُحذف الصلاحية الجديدة (ومنحها تبعاً لها) وجدول الملفات؛ الملفات في المجلد يحذفها المنظّف.
        /// ViewStudyProjects الممنوحة تبقى (لا يُعرف ما كان قبلها).
        /// </summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($"""
                UPDATE StudyProjects SET QualityPhase = 3 WHERE QualityPhase = 4;
                DELETE FROM Permissions WHERE Name = N'UploadStudyExecutionSchedule';
                UPDATE Permissions SET Description = N'{OldEditProjectDescription}' WHERE Name = N'EditStudyProject';
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_StudyProjects_Users_ScheduleSubmittedByUserId",
                table: "StudyProjects");

            migrationBuilder.DropTable(
                name: "StudyScheduleFiles");

            migrationBuilder.DropIndex(
                name: "IX_StudyProjects_ScheduleSubmittedByUserId",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "ScheduleSubmittedAt",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "ScheduleSubmittedByUserId",
                table: "StudyProjects");
        }
    }
}
