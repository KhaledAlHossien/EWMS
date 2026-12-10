using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// موافقة إدارة التصميم على مخطط التنفيذ الزمني (قرار المستخدم 2026-12-10): بعد تأكيد المخطط (الخطوة 4) تراه إدارة التصميم فتوافق عليه
    /// (من ومتى ونسخة التوقيع) أو تعيده إلى التخطيط بسبب، وبعد موافقتها الطباعة والأرشفة. البيانات: المشاريع التي تجاوزت تأكيد المخطط
    /// (الخطوة 4 أو 5) تُعدّ موافقاً عليها بتاريخ تأكيدها (لا موافقة بأثر رجعي)، ومن يملك SignStudyAsDesignManagement يُمنح ViewStudyProjects
    /// ليفتح المشروع ومخططه، ويُعاد وصف الصلاحيتين اللتين تغيّر نصهما (المصدر AppPermissions).
    /// </summary>
    public partial class Study_Schedule_Design_Approval : Migration
    {
        private const string NewDesign = "التوقيع بصفة إدارة التصميم في اعتماد المخططات الأولي، والموافقة على مخطط التنفيذ الزمني أو إعادته إلى التخطيط قبل الطباعة والأرشفة (مشاريع فرعه)";
        private const string OldDesign = "التوقيع بصفة إدارة التصميم في اعتماد المخططات الأولي (مشاريع فرعه)";
        private const string NewUpload = "رفع مخطط التنفيذ الزمني لمشروع (ملف PDF، وملف XML اختياري من Primavera P6 أو MS Project للعرض التفاعلي) بعد اعتماد ضبط الجودة وتأكيد الخطوة لتوافق عليه إدارة التصميم ثم تبدأ الطباعة والأرشفة (مشاريع فرعه — للتخطيط وإدارة المشاريع)";
        private const string OldUpload = "رفع مخطط التنفيذ الزمني لمشروع (ملف PDF، وملف XML اختياري من Primavera P6 أو MS Project للعرض التفاعلي) بعد اعتماد ضبط الجودة وتأكيد الخطوة لتبدأ الطباعة والأرشفة (مشاريع فرعه — للتخطيط وإدارة المشاريع)";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ScheduleApprovedAt",
                table: "StudyProjects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ScheduleApprovedByUserId",
                table: "StudyProjects",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ScheduleReturnReason",
                table: "StudyProjects",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ScheduleReturnedAt",
                table: "StudyProjects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ScheduleSignatureId",
                table: "StudyProjects",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyProjects_ScheduleApprovedByUserId",
                table: "StudyProjects",
                column: "ScheduleApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyProjects_ScheduleSignatureId",
                table: "StudyProjects",
                column: "ScheduleSignatureId");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyProjects_UserSignatures_ScheduleSignatureId",
                table: "StudyProjects",
                column: "ScheduleSignatureId",
                principalTable: "UserSignatures",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StudyProjects_Users_ScheduleApprovedByUserId",
                table: "StudyProjects",
                column: "ScheduleApprovedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql($"""
                -- EXEC: العمود أُضيف في الدفعة نفسها حين يُشغَّل السكربت يدوياً
                EXEC(N'UPDATE StudyProjects SET ScheduleApprovedAt = COALESCE(ScheduleSubmittedAt, ArchivedAt, UpdatedAt, CreatedAt) WHERE QualityPhase IN (4, 5)');
                INSERT INTO RolePermissions (RoleId, PermissionId)
                SELECT DISTINCT rp.RoleId, t.Id
                FROM RolePermissions rp
                JOIN Permissions s ON s.Id = rp.PermissionId AND s.Name = N'SignStudyAsDesignManagement'
                CROSS JOIN Permissions t
                WHERE t.Name = N'ViewStudyProjects'
                  AND NOT EXISTS (SELECT 1 FROM RolePermissions x WHERE x.RoleId = rp.RoleId AND x.PermissionId = t.Id);
                UPDATE Permissions SET Description = N'{NewDesign}' WHERE Name = N'SignStudyAsDesignManagement';
                UPDATE Permissions SET Description = N'{NewUpload}' WHERE Name = N'UploadStudyExecutionSchedule';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // منح ViewStudyProjects يبقى (لا يُعرف أكان قبلها)؛ الوصفان يعودان
            migrationBuilder.Sql($"""
                UPDATE Permissions SET Description = N'{OldDesign}' WHERE Name = N'SignStudyAsDesignManagement';
                UPDATE Permissions SET Description = N'{OldUpload}' WHERE Name = N'UploadStudyExecutionSchedule';
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_StudyProjects_UserSignatures_ScheduleSignatureId",
                table: "StudyProjects");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyProjects_Users_ScheduleApprovedByUserId",
                table: "StudyProjects");

            migrationBuilder.DropIndex(
                name: "IX_StudyProjects_ScheduleApprovedByUserId",
                table: "StudyProjects");

            migrationBuilder.DropIndex(
                name: "IX_StudyProjects_ScheduleSignatureId",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "ScheduleApprovedAt",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "ScheduleApprovedByUserId",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "ScheduleReturnReason",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "ScheduleReturnedAt",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "ScheduleSignatureId",
                table: "StudyProjects");
        }
    }
}
