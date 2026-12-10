using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// اعتماد مخطط التنفيذ الزمني بتواقيع مرتبة بحسب المسار (قرار المستخدم 2026-12-10، يحلّ محلّ موافقة إدارة التصميم وحدها):
    /// المركزية = إدارة التصميم ← إدارة المشاريع ← رئيس الفرع، والفرع الجغرافي = ضبط الجودة ← التنسيق والارتباط ← إدارة المشاريع ← رئيس الفرع.
    /// مالك جديد في StudyApprovals (ScheduleProjectId، بلا حذف متسلسل: مسار ثانٍ إلى الجدول بعد ProjectId — يحذفها حذف المشروع).
    /// البيانات: المشاريع الجارية في الخطوة 4 بلا موافقة تُنشأ لها سطور معلّقة بحسب مسارها (ما وُوفق عليه قبلُ يبقى معتمداً)،
    /// ويُمنح ViewStudyProjects لمن يملك صلاحيات توقيع المخطط ليفتحه، ويُعاد وصف الصلاحيات التي تغيّر نصها (المصدر AppPermissions).
    /// </summary>
    public partial class Study_Schedule_Signers : Migration
    {
        private static readonly Dictionary<string, string> NewTexts = new()
        {
            ["SignStudyAsBranchHead"] = "التوقيع بصفة رئيس الفرع (التكليفات وأوامر البدء ومخططات التنفيذ الزمني وتسليم المشاريع)، وفي معاملات الديوان: الإحالة إلى مدير المشاريع بموافقة أو رفض، أو الإعادة إلى الديوان",
            ["SignStudyAsDesignManagement"] = "التوقيع بصفة إدارة التصميم في اعتماد المخططات الأولي، وأولاً على مخطط التنفيذ الزمني لمشاريع المركزية (مشاريع فرعه)",
            ["SignStudyAsQualityControl"] = "التوقيع بصفة ضبط الجودة في اعتماد المخططات الأولي، واعتماد خطوة ضبط الجودة في المشروع بتوقيعه أو إعادته إلى الأقسام، وأولاً على مخطط التنفيذ الزمني لمشاريع الأفرع الجغرافية (مشاريع فرعه، لقسم ضبط الجودة)",
            ["SignStudyAsProjectManagement"] = "التوقيع بصفة إدارة المشاريع على مخطط التنفيذ الزمني وتسليم المشروع، قبل رئيس الفرع في المسارين (مشاريع فرعه)",
            ["SignStudyAsCoordination"] = "التوقيع بصفة التنسيق والارتباط في مشاريع الأفرع الجغرافية: على مخطط التنفيذ الزمني بعد ضبط الجودة، وأولاً على تسليم المشروع (مشاريع فرعه)",
            ["UploadStudyExecutionSchedule"] = "رفع مخطط التنفيذ الزمني لمشروع (ملف PDF، وملف XML اختياري من Primavera P6 أو MS Project للعرض التفاعلي) بعد اعتماد ضبط الجودة وتأكيد الخطوة لتبدأ تواقيع اعتماده ثم الطباعة والأرشفة (مشاريع فرعه — للتخطيط وإدارة المشاريع)"
        };
        private static readonly Dictionary<string, string> OldTexts = new()
        {
            ["SignStudyAsBranchHead"] = "التوقيع بصفة رئيس الفرع (التكليفات وأوامر البدء وتسليم المشاريع)، وفي معاملات الديوان: الإحالة إلى مدير المشاريع بموافقة أو رفض، أو الإعادة إلى الديوان",
            ["SignStudyAsDesignManagement"] = "التوقيع بصفة إدارة التصميم في اعتماد المخططات الأولي، والموافقة على مخطط التنفيذ الزمني أو إعادته إلى التخطيط قبل الطباعة والأرشفة (مشاريع فرعه)",
            ["SignStudyAsQualityControl"] = "التوقيع بصفة ضبط الجودة في اعتماد المخططات الأولي، واعتماد خطوة ضبط الجودة في المشروع بتوقيعه أو إعادته إلى الأقسام (مشاريع فرعه، لقسم ضبط الجودة)",
            ["SignStudyAsProjectManagement"] = "التوقيع بصفة إدارة المشاريع على تسليم المشروع: أولاً في المركزية، وبعد التنسيق والارتباط في الأفرع الجغرافية (مشاريع فرعه)",
            ["SignStudyAsCoordination"] = "التوقيع بصفة التنسيق والارتباط أولاً على تسليم مشاريع الأفرع الجغرافية (مشاريع فرعه)",
            ["UploadStudyExecutionSchedule"] = "رفع مخطط التنفيذ الزمني لمشروع (ملف PDF، وملف XML اختياري من Primavera P6 أو MS Project للعرض التفاعلي) بعد اعتماد ضبط الجودة وتأكيد الخطوة لتوافق عليه إدارة التصميم ثم تبدأ الطباعة والأرشفة (مشاريع فرعه — للتخطيط وإدارة المشاريع)"
        };

        private static string Texts(Dictionary<string, string> texts) =>
            string.Join(Environment.NewLine, texts.Select(t => $"UPDATE Permissions SET Description = N'{t.Value}' WHERE Name = N'{t.Key}';"));
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StudyApprovals_OneOwner",
                table: "StudyApprovals");

            migrationBuilder.AddColumn<int>(
                name: "ScheduleProjectId",
                table: "StudyApprovals",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyApprovals_ScheduleProjectId_SignerRole",
                table: "StudyApprovals",
                columns: new[] { "ScheduleProjectId", "SignerRole" },
                unique: true,
                filter: "[ScheduleProjectId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudyApprovals_OneOwner",
                table: "StudyApprovals",
                sql: "(CASE WHEN [AssignmentId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ResponseId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [StartOrderId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [DesignApprovalId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ProjectId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [DiwanTransactionId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ScheduleProjectId] IS NULL THEN 0 ELSE 1 END) = 1");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyApprovals_StudyProjects_ScheduleProjectId",
                table: "StudyApprovals",
                column: "ScheduleProjectId",
                principalTable: "StudyProjects",
                principalColumn: "Id");

            migrationBuilder.Sql($"""
                -- EXEC: العمود أُضيف في الدفعة نفسها حين يُشغَّل السكربت يدوياً. الصفات: 6 إدارة التصميم، 7 ضبط الجودة، 9 التنسيق، 8 إدارة المشاريع، 4 رئيس الفرع
                EXEC(N'
                WITH waiting AS (
                    SELECT p.Id, b.Track FROM StudyProjects p
                    JOIN StudyRequests r ON r.Id = p.RequestId
                    JOIN StudyBranches b ON b.Id = r.StudyBranchId
                    WHERE p.Status = 1 AND p.QualityPhase = 4 AND p.ScheduleApprovedAt IS NULL)
                INSERT INTO StudyApprovals (ScheduleProjectId, SignerRole, SortOrder, Decision)
                SELECT w.Id, s.SignerRole, s.SortOrder, 1
                FROM waiting w
                JOIN (VALUES (1, 6, 1), (1, 8, 2), (1, 4, 3), (2, 7, 1), (2, 9, 2), (2, 8, 3), (2, 4, 4)) s(Track, SignerRole, SortOrder) ON s.Track = w.Track');
                INSERT INTO RolePermissions (RoleId, PermissionId)
                SELECT DISTINCT rp.RoleId, t.Id
                FROM RolePermissions rp
                JOIN Permissions s ON s.Id = rp.PermissionId AND s.Name IN (N'SignStudyAsDesignManagement', N'SignStudyAsQualityControl',
                    N'SignStudyAsCoordination', N'SignStudyAsProjectManagement', N'SignStudyAsBranchHead')
                CROSS JOIN Permissions t
                WHERE t.Name = N'ViewStudyProjects'
                  AND NOT EXISTS (SELECT 1 FROM RolePermissions x WHERE x.RoleId = rp.RoleId AND x.PermissionId = t.Id);
                {Texts(NewTexts)}
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // سطور المخطط تُحذف (القيد القديم لا يعرف مالكها)؛ منح ViewStudyProjects يبقى (لا يُعرف أكان قبلها)
            migrationBuilder.Sql($"""
                DELETE FROM StudyApprovals WHERE ScheduleProjectId IS NOT NULL;
                {Texts(OldTexts)}
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_StudyApprovals_StudyProjects_ScheduleProjectId",
                table: "StudyApprovals");

            migrationBuilder.DropIndex(
                name: "IX_StudyApprovals_ScheduleProjectId_SignerRole",
                table: "StudyApprovals");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StudyApprovals_OneOwner",
                table: "StudyApprovals");

            migrationBuilder.DropColumn(
                name: "ScheduleProjectId",
                table: "StudyApprovals");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudyApprovals_OneOwner",
                table: "StudyApprovals",
                sql: "(CASE WHEN [AssignmentId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ResponseId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [StartOrderId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [DesignApprovalId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ProjectId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [DiwanTransactionId] IS NULL THEN 0 ELSE 1 END) = 1");
        }
    }
}
