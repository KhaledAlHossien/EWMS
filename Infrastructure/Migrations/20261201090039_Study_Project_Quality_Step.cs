using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// خطوة ضبط الجودة الإلزامية في المشروع (قرار المستخدم 2026-12-01):
    /// 1) StudyProjects.QualityPhase (1 عمل الأقسام، 2 عند ضبط الجودة، 3 اعتمده) مع بيانات الإحالة والإعادة والاعتماد وتوقيعه،
    ///    وProjectStages.IsQualityControl.
    /// 2) المشاريع المكتملة وما طلبُ إنجازه قيد التوقيع = 3 (لا تُعاد إلى الجودة)، وغيرها = 1.
    /// 3) نصّا EditStudyProject وSignStudyAsQualityControl، ومنح أدوار ضبط الجودة صلاحيات المراحل والمهام ورؤية المشروع كاملاً.
    /// </summary>
    public partial class Study_Project_Quality_Step : Migration
    {
        private static readonly (string Name, string Description, string OldDescription)[] Descriptions =
        [
            ("SignStudyAsQualityControl",
                "التوقيع بصفة ضبط الجودة في اعتماد المخططات الأولي، واعتماد خطوة ضبط الجودة في المشروع بتوقيعه أو إعادته إلى الأقسام (مشاريع فرعه، لقسم ضبط الجودة)",
                "التوقيع بصفة ضبط الجودة في اعتماد المخططات الأولي (مشاريع فرعه)"),
            ("EditStudyProject",
                "تعديل بيانات مشروع، وإحالته إلى ضبط الجودة بعد إغلاق مراحل العمل، وطلب اعتماد إنجازه بعد اعتماد الجودة (مشاريع فرعه)",
                "تعديل بيانات مشروع وطلب اعتماد إنجازه (مشاريع فرعه)")
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "QualityApprovedAt",
                table: "StudyProjects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "QualityApprovedByUserId",
                table: "StudyProjects",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "QualityPhase",
                table: "StudyProjects",
                type: "int",
                nullable: false,
                defaultValue: 1);   // عمل الأقسام (القيد الافتراضي للصفوف القائمة فقط؛ النموذج بلا HasDefaultValue)

            migrationBuilder.AddColumn<DateTime>(
                name: "QualityReferredAt",
                table: "StudyProjects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "QualityReturnReason",
                table: "StudyProjects",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "QualityReturnedAt",
                table: "StudyProjects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "QualitySignatureId",
                table: "StudyProjects",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsQualityControl",
                table: "ProjectStages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_StudyProjects_BranchId_QualityPhase",
                table: "StudyProjects",
                columns: new[] { "BranchId", "QualityPhase" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyProjects_QualityApprovedByUserId",
                table: "StudyProjects",
                column: "QualityApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyProjects_QualitySignatureId",
                table: "StudyProjects",
                column: "QualitySignatureId");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyProjects_UserSignatures_QualitySignatureId",
                table: "StudyProjects",
                column: "QualitySignatureId",
                principalTable: "UserSignatures",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StudyProjects_Users_QualityApprovedByUserId",
                table: "StudyProjects",
                column: "QualityApprovedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // 2) المكتمل، وما طلبُ إنجازه قيد التوقيع (سطر معلّق بلا رفض)، تجاوزا الخطوة قبل وجودها
            migrationBuilder.Sql("""
                UPDATE p SET p.QualityPhase = 3
                FROM StudyProjects p
                WHERE p.Status = 3
                   OR (EXISTS (SELECT 1 FROM StudyApprovals a WHERE a.ProjectId = p.Id AND a.Decision = 1)
                       AND NOT EXISTS (SELECT 1 FROM StudyApprovals a WHERE a.ProjectId = p.Id AND a.Decision = 4));
                """);

            foreach (var (name, description, _) in Descriptions)
                migrationBuilder.Sql($"UPDATE Permissions SET Description = N'{description}' WHERE Name = N'{name}';");

            // 3) قسم ضبط الجودة يضيف مراحله ومهامها ويراجع المشروع كاملاً
            migrationBuilder.Sql("""
                INSERT INTO RolePermissions (RoleId, PermissionId)
                SELECT DISTINCT rp.RoleId, t.Id
                FROM RolePermissions rp
                JOIN Permissions q ON q.Id = rp.PermissionId AND q.Name = N'SignStudyAsQualityControl'
                CROSS JOIN Permissions t
                WHERE t.Name IN (N'CreateStudyStage', N'EditStudyStage', N'DeleteStudyStage', N'CloseStudyStage',
                                 N'CreateStudyTask', N'EditStudyTask', N'DeleteStudyTask',
                                 N'ViewStudyProjects', N'ViewFullStudyProject')
                  AND NOT EXISTS (SELECT 1 FROM RolePermissions x WHERE x.RoleId = rp.RoleId AND x.PermissionId = t.Id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // الصلاحيات الممنوحة لأدوار ضبط الجودة تبقى (لا يُعرف ما كان قبلها)
            foreach (var (name, _, oldDescription) in Descriptions)
                migrationBuilder.Sql($"UPDATE Permissions SET Description = N'{oldDescription}' WHERE Name = N'{name}';");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyProjects_UserSignatures_QualitySignatureId",
                table: "StudyProjects");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyProjects_Users_QualityApprovedByUserId",
                table: "StudyProjects");

            migrationBuilder.DropIndex(
                name: "IX_StudyProjects_BranchId_QualityPhase",
                table: "StudyProjects");

            migrationBuilder.DropIndex(
                name: "IX_StudyProjects_QualityApprovedByUserId",
                table: "StudyProjects");

            migrationBuilder.DropIndex(
                name: "IX_StudyProjects_QualitySignatureId",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "QualityApprovedAt",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "QualityApprovedByUserId",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "QualityPhase",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "QualityReferredAt",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "QualityReturnReason",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "QualityReturnedAt",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "QualitySignatureId",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "IsQualityControl",
                table: "ProjectStages");
        }
    }
}
