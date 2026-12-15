using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Study_Project_Followers : Migration
    {
        /// <inheritdoc />
        // متابعة مشاريع الدراسات (2026-12-15): صلاحية FollowStudyProjects تُشعر حاملها بكل محطة في مشاريع فرعه حتى التسليم.
        // بيانات فقط: الصف ومنحه لكل دور يملك التوقيع بصفة إدارة المشاريع (ومعها عرض المشاريع ليفتح ما يصله).
        private const string Permission = "FollowStudyProjects";
        private const string PermissionText = "متابعة مشاريع فرعه من إنشائها حتى تسليمها: إشعار عند كل محطة (الفريق والمراحل والجودة والجدول الزمني لتنفيذ المشروع والطباعة والأرشفة والتسليم)، في المسارين — لإدارة المشاريع";

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($"""
                IF NOT EXISTS (SELECT 1 FROM Permissions WHERE Name = N'{Permission}')
                    INSERT INTO Permissions (Name, Description) VALUES (N'{Permission}', N'{PermissionText}');

                INSERT INTO RolePermissions (RoleId, PermissionId)
                SELECT DISTINCT rp.RoleId, t.Id
                FROM RolePermissions rp
                JOIN Permissions s ON s.Id = rp.PermissionId AND s.Name = N'SignStudyAsProjectManagement'
                CROSS JOIN Permissions t
                WHERE t.Name IN (N'{Permission}', N'ViewStudyProjects')
                  AND NOT EXISTS (SELECT 1 FROM RolePermissions x WHERE x.RoleId = rp.RoleId AND x.PermissionId = t.Id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // منحه يُحذف معه (cascade)؛ عرض المشاريع يبقى
            migrationBuilder.Sql($"DELETE FROM Permissions WHERE Name = N'{Permission}';");
        }
    }
}
