using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Study_Quality_Report_Stage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsQualityReport",
                table: "StageTasks",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsQualityReport",
                table: "ProjectStages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "StudyQualityReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    ReferredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Size = table.Column<long>(type: "bigint", nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    UploadedByUserId = table.Column<int>(type: "int", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyQualityReports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyQualityReports_StudyProjects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "StudyProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StudyQualityReports_Users_UploadedByUserId",
                        column: x => x.UploadedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudyQualityReports_ProjectId_ReferredAt",
                table: "StudyQualityReports",
                columns: new[] { "ProjectId", "ReferredAt" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyQualityReports_StorageKey",
                table: "StudyQualityReports",
                column: "StorageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyQualityReports_UploadedByUserId",
                table: "StudyQualityReports",
                column: "UploadedByUserId");

            // المشاريع الجارية (أو المعلّقة) عند ضبط الجودة الآن: تُنشأ مرحلتها الإلزامية «تقرير ضبط الجودة» ومهمة رفعه آخر مراحلها،
            // لقسم ضبط الجودة في فرعها (أصغر قسم لحامل نشِط لصلاحية SignStudyAsQualityControl — كما في الكود). بلا قسم جودة لا شيء.
            // غيرها: مرحلة التنفيذ تنشئها الإحالة، وما بعد الاعتماد لا يُطلب منه تقرير بأثر رجعي.
            migrationBuilder.Sql(@"
DECLARE @targets TABLE (ProjectId int, DepartmentId int, UserId int, StageName nvarchar(200), SortOrder int);
INSERT INTO @targets (ProjectId, DepartmentId, UserId, StageName, SortOrder)
SELECT p.Id,
       q.DepartmentId,
       p.CreatedByUserId,
       CASE WHEN EXISTS (SELECT 1 FROM ProjectStages s WHERE s.ProjectId = p.Id AND s.Name = N'تقرير ضبط الجودة')
            THEN N'تقرير ضبط الجودة (إلزامية)' ELSE N'تقرير ضبط الجودة' END,
       ISNULL((SELECT MAX(s.SortOrder) FROM ProjectStages s WHERE s.ProjectId = p.Id), 0) + 1
FROM StudyProjects p
CROSS APPLY (
    SELECT MIN(u.DepartmentId) AS DepartmentId
    FROM Users u
    JOIN RolePermissions rp ON rp.RoleId = u.RoleId
    JOIN Permissions pe ON pe.Id = rp.PermissionId AND pe.Name = N'SignStudyAsQualityControl'
    WHERE u.IsActive = 1 AND u.BranchId = p.BranchId AND u.DepartmentId IS NOT NULL
) q
WHERE p.QualityPhase = 2 AND p.Status IN (1, 2) AND q.DepartmentId IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM ProjectStages s WHERE s.ProjectId = p.Id AND s.IsQualityReport = 1);

INSERT INTO ProjectStages (ProjectId, Name, LinkedDocument, IsQualityControl, IsQualityReport, ResponsibleDepartmentId, SortOrder, Weight, Status)
SELECT ProjectId, StageName, 0, 1, 1, DepartmentId, SortOrder, 0, 1 FROM @targets;

INSERT INTO StageTasks (StageId, TargetType, DepartmentId, AssignedByUserId, Title, Description, Progress, Weight, Status, IsQualityReport, CreatedAt)
SELECT s.Id, 1, t.DepartmentId, t.UserId, N'رفع تقرير ضبط الجودة', N'ارفع تقرير ضبط الجودة ملفاً بصيغة PDF — تكتمل المهمة برفعه',
       0, 100, 1, 1, GETDATE()
FROM @targets t
JOIN ProjectStages s ON s.ProjectId = t.ProjectId AND s.IsQualityReport = 1;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // المرحلة الإلزامية ومهمتها تبقيان مرحلة جودة عادية (لا يُحذف عمل قد يكون أُضيف إليها)
            migrationBuilder.DropTable(
                name: "StudyQualityReports");

            migrationBuilder.DropColumn(
                name: "IsQualityReport",
                table: "StageTasks");

            migrationBuilder.DropColumn(
                name: "IsQualityReport",
                table: "ProjectStages");
        }
    }
}
