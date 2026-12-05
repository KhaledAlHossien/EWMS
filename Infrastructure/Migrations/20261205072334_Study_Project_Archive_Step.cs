using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// خطوتا «الطباعة والأرشفة» و«تسليم المشروع» بعد مخطط التنفيذ الزمني (قرار المستخدم 2026-12-05): المرحلة 5 (Archived) ومن أكّدها ومتى.
    /// البيانات: المشاريع المكتملة في الخطوة 4 أو التي طُلب إنجازها ولم يُقرَّر بعد تُنقل إلى 5 (لا يُطلب منها طباعة بأثر رجعي)،
    /// وتُعاد كتابة وصف الصلاحيات التي تغيّر نصها (المصدر AppPermissions). الصلاحية الجديدة ArchiveStudyProjectDrawings يضيفها المُهيِّئ
    /// لمدير النظام وحده — تُمنح لدور مكتب الطباعة والأرشفة من صفحة الأدوار. سطور توقيع الإنجاز المعلّقة تبقى كما أُنشئت.
    /// </summary>
    public partial class Study_Project_Archive_Step : Migration
    {
        private const string NewSignStudyAsBranchHead = "التوقيع بصفة رئيس الفرع (التكليفات وأوامر البدء وتسليم المشاريع)، وفي معاملات الديوان: الإحالة إلى مدير المشاريع بموافقة أو رفض، أو الإعادة إلى الديوان";
        private const string OldSignStudyAsBranchHead = "التوقيع بصفة رئيس الفرع (التكليفات وأوامر البدء وإنجاز المشاريع)، وفي معاملات الديوان: الإحالة إلى مدير المشاريع بموافقة أو رفض، أو الإعادة إلى الديوان";
        private const string NewSignStudyAsProjectManagement = "التوقيع بصفة إدارة المشاريع على تسليم المشروع: أولاً في المركزية، وبعد التنسيق والارتباط في الأفرع الجغرافية (مشاريع فرعه)";
        private const string OldSignStudyAsProjectManagement = "التوقيع بصفة إدارة المشاريع على إنجاز المشروع (مشاريع فرعه)";
        private const string NewSignStudyAsCoordination = "التوقيع بصفة التنسيق والارتباط أولاً على تسليم مشاريع الأفرع الجغرافية (مشاريع فرعه)";
        private const string OldSignStudyAsCoordination = "التوقيع بصفة التنسيق والارتباط على إنجاز دراسات الأفرع الجغرافية (مشاريع فرعه)";
        private const string NewEditStudyProject = "تعديل بيانات مشروع، وإحالته إلى ضبط الجودة بعد إغلاق مراحل العمل (مشاريع فرعه)";
        private const string OldEditStudyProject = "تعديل بيانات مشروع، وإحالته إلى ضبط الجودة بعد إغلاق مراحل العمل، وطلب اعتماد إنجازه بعد اعتماد الجودة ورفع مخطط التنفيذ الزمني (مشاريع فرعه)";
        private const string NewUploadStudyExecutionSchedule = "رفع مخطط التنفيذ الزمني لمشروع (ملف PDF، وملف XML اختياري من Primavera P6 أو MS Project للعرض التفاعلي) بعد اعتماد ضبط الجودة وتأكيد الخطوة لتبدأ الطباعة والأرشفة (مشاريع فرعه — للتخطيط وإدارة المشاريع)";
        private const string OldUploadStudyExecutionSchedule = "رفع مخطط التنفيذ الزمني لمشروع (ملف PDF، وملف XML اختياري من Primavera P6 أو MS Project للعرض التفاعلي) بعد اعتماد ضبط الجودة وتأكيد الخطوة ليُطلب الإنجاز (مشاريع فرعه — للتخطيط وإدارة المشاريع)";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ArchivedAt",
                table: "StudyProjects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ArchivedByUserId",
                table: "StudyProjects",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyProjects_ArchivedByUserId",
                table: "StudyProjects",
                column: "ArchivedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyProjects_Users_ArchivedByUserId",
                table: "StudyProjects",
                column: "ArchivedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // المكتمل في الخطوة 4، والذي ينتظر توقيع الإنجاز (سطر معلّق بلا رفض) — طُبع ما يُسلَّم قبل هذه الخطوة
            migrationBuilder.Sql("""
                UPDATE p SET p.QualityPhase = 5
                FROM StudyProjects p
                WHERE p.QualityPhase = 4
                  AND (p.Status = 3
                       OR (EXISTS (SELECT 1 FROM StudyApprovals a WHERE a.ProjectId = p.Id AND a.Decision = 1)
                           AND NOT EXISTS (SELECT 1 FROM StudyApprovals a WHERE a.ProjectId = p.Id AND a.Decision = 4)));
                """);

            migrationBuilder.Sql($"""
                UPDATE Permissions SET Description = N'{NewSignStudyAsBranchHead}' WHERE Name = N'SignStudyAsBranchHead';
                UPDATE Permissions SET Description = N'{NewSignStudyAsProjectManagement}' WHERE Name = N'SignStudyAsProjectManagement';
                UPDATE Permissions SET Description = N'{NewSignStudyAsCoordination}' WHERE Name = N'SignStudyAsCoordination';
                UPDATE Permissions SET Description = N'{NewEditStudyProject}' WHERE Name = N'EditStudyProject';
                UPDATE Permissions SET Description = N'{NewUploadStudyExecutionSchedule}' WHERE Name = N'UploadStudyExecutionSchedule';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($"""
                UPDATE StudyProjects SET QualityPhase = 4 WHERE QualityPhase = 5;
                DELETE FROM Permissions WHERE Name = N'ArchiveStudyProjectDrawings';
                UPDATE Permissions SET Description = N'{OldSignStudyAsBranchHead}' WHERE Name = N'SignStudyAsBranchHead';
                UPDATE Permissions SET Description = N'{OldSignStudyAsProjectManagement}' WHERE Name = N'SignStudyAsProjectManagement';
                UPDATE Permissions SET Description = N'{OldSignStudyAsCoordination}' WHERE Name = N'SignStudyAsCoordination';
                UPDATE Permissions SET Description = N'{OldEditStudyProject}' WHERE Name = N'EditStudyProject';
                UPDATE Permissions SET Description = N'{OldUploadStudyExecutionSchedule}' WHERE Name = N'UploadStudyExecutionSchedule';
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_StudyProjects_Users_ArchivedByUserId",
                table: "StudyProjects");

            migrationBuilder.DropIndex(
                name: "IX_StudyProjects_ArchivedByUserId",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "ArchivedAt",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "ArchivedByUserId",
                table: "StudyProjects");
        }
    }
}
