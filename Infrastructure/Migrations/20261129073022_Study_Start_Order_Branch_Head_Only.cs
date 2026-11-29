using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// أمر البدء يوقّعه رئيس الفرع وحده (قرار المستخدم 2026-11-29): بيانات فقط، بلا تغيير في الجداول.
    /// أوامر البدء التي تنتظر التوقيع يُحذف منها سطر «رئيس القسم المختص» ما دام معلّقاً، فيصل التوقيع إلى رئيس الفرع مباشرة؛
    /// السطور الموقّعة سابقاً تبقى كما هي (تاريخ وطباعة). وتُحذف صلاحية SignStudyAsCompetentDepartment (منحها يُحذف معها).
    /// </summary>
    public partial class Study_Start_Order_Branch_Head_Only : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Status 2 = PendingApproval، SignerRole 3 = رئيس القسم المختص، 4 = رئيس الفرع، Decision 1 = Pending
            migrationBuilder.Sql(@"
DELETE a FROM StudyApprovals a
INNER JOIN StudyStartOrders o ON o.Id = a.StartOrderId
WHERE o.Status = 2 AND a.SignerRole = 3 AND a.Decision = 1;

UPDATE a SET SortOrder = 1 FROM StudyApprovals a
INNER JOIN StudyStartOrders o ON o.Id = a.StartOrderId
WHERE o.Status = 2 AND a.SignerRole = 4
  AND NOT EXISTS (SELECT 1 FROM StudyApprovals x WHERE x.StartOrderId = a.StartOrderId AND x.Id <> a.Id);

DELETE FROM Permissions WHERE Name = N'SignStudyAsCompetentDepartment';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // تعود الصلاحية بلا منحها السابق (يمنحها المدير العام من صفحة الأدوار)، ويعود سطر القسم المختص معلّقاً قبل رئيس الفرع
            // لأوامر البدء التي ما زالت تنتظر رئيس الفرع وحده
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM Permissions WHERE Name = N'SignStudyAsCompetentDepartment')
    INSERT INTO Permissions (Name, Description)
    VALUES (N'SignStudyAsCompetentDepartment', N'التوقيع بصفة رئيس القسم المختص (أوامر البدء التي قسمه هو المختص فيها)');

UPDATE a SET SortOrder = 2 FROM StudyApprovals a
INNER JOIN StudyStartOrders o ON o.Id = a.StartOrderId
WHERE o.Status = 2 AND a.SignerRole = 4 AND a.Decision = 1
  AND NOT EXISTS (SELECT 1 FROM StudyApprovals x WHERE x.StartOrderId = a.StartOrderId AND x.Id <> a.Id);

INSERT INTO StudyApprovals (StartOrderId, SignerRole, SortOrder, Decision)
SELECT a.StartOrderId, 3, 1, 1 FROM StudyApprovals a
INNER JOIN StudyStartOrders o ON o.Id = a.StartOrderId
WHERE o.Status = 2 AND a.SignerRole = 4 AND a.Decision = 1 AND a.SortOrder = 2
  AND NOT EXISTS (SELECT 1 FROM StudyApprovals x WHERE x.StartOrderId = a.StartOrderId AND x.Id <> a.Id);");
        }
    }
}
