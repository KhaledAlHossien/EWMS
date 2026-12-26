using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    /// <summary>
    /// إصدار المشروع الذي تُحسب فيه كل مرحلة (طلب الواجهة 2026-12-26): سقف الأوزان ونسبة الإنجاز والإحالة إلى الجودة من مراحل
    /// الإصدار الحالي وحدها. الموجود = 1؛ وفي مشروع أُعيد فتحه قبل هذه الهجرة: المرحلة المفتوحة من آخر إصدار، والمغلقة من آخر إصدار
    /// فُتح قبل إغلاقها (مراحل المستندات تبقى 1).
    /// </summary>
    public partial class Study_Stage_Project_Version : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ProjectVersion",
                table: "ProjectStages",
                type: "int",
                nullable: false,
                defaultValue: 1);

            // EXEC: العمود أُضيف للتو، فيُترجم الأمر وحده حتى في سكربت واحد
            migrationBuilder.Sql(@"EXEC(N'UPDATE s SET s.[ProjectVersion] = v.[Version]
FROM [ProjectStages] s
CROSS APPLY (SELECT MAX(r.[Version]) AS [Version] FROM [StudyProjectRevisions] r
             WHERE r.[ProjectId] = s.[ProjectId] AND (s.[ClosedAt] IS NULL OR s.[ClosedAt] >= r.[ReopenedAt])) v
WHERE s.[LinkedDocument] = 0 AND v.[Version] IS NOT NULL');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProjectVersion",
                table: "ProjectStages");
        }
    }
}
