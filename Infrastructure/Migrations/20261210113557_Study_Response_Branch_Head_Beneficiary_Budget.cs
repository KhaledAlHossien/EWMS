using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// قرار المستخدم 2026-12-10:
    /// 1) التكليف الداخلي: حقل اختياري «ميزانية مرصودة للجهة المستفيدة» (BeneficiaryBudget).
    /// 2) إشعار الرد: رئيس الفرع يوقّع أخيراً بعد التخطيط وإدارة المشاريع، قبل إرساله للديوان.
    ///    الردود بانتظار الاعتماد الآن تأخذ سطر رئيس الفرع معلّقاً بعد التخطيط (بلا إشعار: يجدها في «بانتظار توقيعي»).
    ///    الردود المعتمدة قبله تبقى كما هي؛ وتعديل تخطيطي بعد رفض مركزي يضيف السطر عندها (RequestStudyDiwanRevision).
    /// </summary>
    public partial class Study_Response_Branch_Head_Beneficiary_Budget : Migration
    {
        private const string NewText = "التوقيع بصفة رئيس الفرع (التكليفات وإشعارات الرد قبل الديوان وأوامر البدء ومخططات التنفيذ الزمني)، وفي معاملات الديوان: الإحالة إلى مدير المشاريع بموافقة أو رفض، أو الإعادة إلى الديوان";
        private const string OldText = "التوقيع بصفة رئيس الفرع (التكليفات وأوامر البدء ومخططات التنفيذ الزمني)، وفي معاملات الديوان: الإحالة إلى مدير المشاريع بموافقة أو رفض، أو الإعادة إلى الديوان";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "BeneficiaryBudget",
                table: "StudyAssignments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            // SignerRole 4 = رئيس الفرع، Decision 1 = معلّق، Status 2 = بانتظار الاعتماد
            migrationBuilder.Sql("""
                INSERT INTO StudyApprovals (ResponseId, SignerRole, SortOrder, Decision)
                SELECT r.Id, 4, ISNULL((SELECT MAX(a.SortOrder) FROM StudyApprovals a WHERE a.ResponseId = r.Id), 0) + 1, 1
                FROM StudyAssignmentResponses r
                WHERE r.Status = 2
                  AND NOT EXISTS (SELECT 1 FROM StudyApprovals a WHERE a.ResponseId = r.Id AND a.SignerRole = 4);
                """);

            migrationBuilder.Sql($"UPDATE Permissions SET Description = N'{NewText}' WHERE Name = N'SignStudyAsBranchHead';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // يعود الرد إلى توقيعين: تُحذف سطور رئيس الفرع على الردود (المعلّقة والموقّعة)
            migrationBuilder.Sql("DELETE FROM StudyApprovals WHERE ResponseId IS NOT NULL AND SignerRole = 4;");
            migrationBuilder.Sql($"UPDATE Permissions SET Description = N'{OldText}' WHERE Name = N'SignStudyAsBranchHead';");

            migrationBuilder.DropColumn(
                name: "BeneficiaryBudget",
                table: "StudyAssignments");
        }
    }
}
