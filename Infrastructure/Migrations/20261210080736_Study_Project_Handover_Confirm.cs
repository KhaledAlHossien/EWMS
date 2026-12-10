using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// تسليم المشروع بتأكيد واحد (قرار المستخدم 2026-12-10): ConfirmStudyProjectHandover للديوان والتنسيق والارتباط بدل تواقيع
    /// إدارة المشاريع ورئيس الفرع والتنسيق. يُحفظ من أكّد ومتى (HandedOverByUserId/HandedOverAt)، وتُحذف سطور التسليم التي لم تُقرَّر بعد
    /// لمشاريع جارية (ما وُقّع منها يبقى في السجل)، فيؤكد تسليمها من يملك الصلاحية الجديدة. تُمنح الصلاحية (و ViewStudyProjects)
    /// للأدوار التي تملك EditStudyDiwanTransaction أو SignStudyAsCoordination، ويُعاد وصف الصلاحيات التي تغيّر نصها.
    /// </summary>
    public partial class Study_Project_Handover_Confirm : Migration
    {
        private const string Permission = "ConfirmStudyProjectHandover";
        private const string PermissionText = "تأكيد تسليم المشروع بعد الطباعة والأرشفة فيكتمل، مركزياً كان أو جغرافياً (مشاريع فرعه — للديوان والتنسيق والارتباط)";

        private static readonly Dictionary<string, string> NewTexts = new()
        {
            ["SignStudyAsBranchHead"] = "التوقيع بصفة رئيس الفرع (التكليفات وأوامر البدء ومخططات التنفيذ الزمني)، وفي معاملات الديوان: الإحالة إلى مدير المشاريع بموافقة أو رفض، أو الإعادة إلى الديوان",
            ["SignStudyAsProjectManagement"] = "التوقيع بصفة إدارة المشاريع على مخطط التنفيذ الزمني، قبل رئيس الفرع في المسارين (مشاريع فرعه)",
            ["SignStudyAsCoordination"] = "التوقيع بصفة التنسيق والارتباط في مشاريع الأفرع الجغرافية: على مخطط التنفيذ الزمني بعد ضبط الجودة (مشاريع فرعه)",
            ["ArchiveStudyProjectDrawings"] = "الطباعة والأرشفة: عرض مخططات المشروع وملفاتها وطباعتها بعد اعتماد مخطط التنفيذ الزمني، وتأكيد الخطوة ليصير المشروع بانتظار تأكيد تسليمه (مشاريع فرعه — لمكتب الطباعة والأرشفة)"
        };
        private static readonly Dictionary<string, string> OldTexts = new()
        {
            ["SignStudyAsBranchHead"] = "التوقيع بصفة رئيس الفرع (التكليفات وأوامر البدء ومخططات التنفيذ الزمني وتسليم المشاريع)، وفي معاملات الديوان: الإحالة إلى مدير المشاريع بموافقة أو رفض، أو الإعادة إلى الديوان",
            ["SignStudyAsProjectManagement"] = "التوقيع بصفة إدارة المشاريع على مخطط التنفيذ الزمني وتسليم المشروع، قبل رئيس الفرع في المسارين (مشاريع فرعه)",
            ["SignStudyAsCoordination"] = "التوقيع بصفة التنسيق والارتباط في مشاريع الأفرع الجغرافية: على مخطط التنفيذ الزمني بعد ضبط الجودة، وأولاً على تسليم المشروع (مشاريع فرعه)",
            ["ArchiveStudyProjectDrawings"] = "الطباعة والأرشفة: عرض مخططات المشروع وملفاتها وطباعتها بعد تأكيد مخطط التنفيذ الزمني، وتأكيد الخطوة ليُرسل تسليم المشروع للتوقيع (مشاريع فرعه — لمكتب الطباعة والأرشفة)"
        };

        private static string Texts(Dictionary<string, string> texts) =>
            string.Join(Environment.NewLine, texts.Select(t => $"UPDATE Permissions SET Description = N'{t.Value}' WHERE Name = N'{t.Key}';"));

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "HandedOverAt",
                table: "StudyProjects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HandedOverByUserId",
                table: "StudyProjects",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyProjects_HandedOverByUserId",
                table: "StudyProjects",
                column: "HandedOverByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyProjects_Users_HandedOverByUserId",
                table: "StudyProjects",
                column: "HandedOverByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql($"""
                IF NOT EXISTS (SELECT 1 FROM Permissions WHERE Name = N'{Permission}')
                    INSERT INTO Permissions (Name, Description) VALUES (N'{Permission}', N'{PermissionText}');

                -- سطور التسليم التي لم تُقرَّر لمشاريع جارية: تُحذف (ما وُقّع يبقى)، ويُؤكَّد التسليم بالصلاحية الجديدة
                DELETE a FROM StudyApprovals a
                JOIN StudyProjects p ON p.Id = a.ProjectId
                WHERE a.Decision = 1 AND p.Status = 1;

                INSERT INTO RolePermissions (RoleId, PermissionId)
                SELECT DISTINCT rp.RoleId, t.Id
                FROM RolePermissions rp
                JOIN Permissions s ON s.Id = rp.PermissionId AND s.Name IN (N'EditStudyDiwanTransaction', N'SignStudyAsCoordination')
                CROSS JOIN Permissions t
                WHERE t.Name IN (N'{Permission}', N'ViewStudyProjects')
                  AND NOT EXISTS (SELECT 1 FROM RolePermissions x WHERE x.RoleId = rp.RoleId AND x.PermissionId = t.Id);
                {Texts(NewTexts)}
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // السطور المحذوفة لا تُستعاد: المشروع الذي بقي في الخطوة 5 يُؤكَّد بالأرشفة من جديد بعد إرجاعه يدوياً إن لزم
            migrationBuilder.Sql($"""
                DELETE FROM Permissions WHERE Name = N'{Permission}';
                {Texts(OldTexts)}
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_StudyProjects_Users_HandedOverByUserId",
                table: "StudyProjects");

            migrationBuilder.DropIndex(
                name: "IX_StudyProjects_HandedOverByUserId",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "HandedOverAt",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "HandedOverByUserId",
                table: "StudyProjects");
        }
    }
}
