using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// مراحل المشاريع بلا أنواع مراحل ثابتة (قرار المستخدم 2026-12-01: المشاريع لا تتشابه) — مكتوبة يدوياً
    /// (EF أراد إعادة تسمية StageTypeId إلى LinkedDocument وحذف الأنواع قبل نسخها):
    /// 1) كل مرحلة تأخذ اسمها ومستندها من نوعها؛ مراحل المستندات باسم المستند الثابت ووزن 0 (لا تدخل في نسبة الإنجاز).
    /// 2) مرحلة «معاملة الديوان» مغلقة للمشاريع التي لأمر بدئها معاملة ديوان، قبل مرحلة أمر البدء.
    /// 3) حذف StudyStageTypes والعمود StageTypeId، واسم المرحلة فريد في المشروع.
    /// 4) صلاحيات المراحل والمهام: نصّ حدّها الجديد (قاعدة مسار المشروع)، وتُمنح لأدوار رؤساء التنسيق والارتباط.
    /// </summary>
    public partial class Study_Stages_Without_Types : Migration
    {
        private const string PlanBoundary = "مشاريع فرعه: مشروع الفرع الجغرافي لقسم التنسيق والارتباط وحده، ومشروع المركزية لغيره";

        private static readonly (string Name, string Description, string OldDescription)[] Descriptions =
        [
            ("ViewStudyLookups", "عرض قوائم الدراسات: أنواع المرفقات والاختصاصات الهندسية وأفرع الدراسات",
                "عرض قوائم الدراسات: أنواع المراحل وأنواع المرفقات والاختصاصات الهندسية وأفرع الدراسات"),
            ("CreateStudyStage", $"إضافة مرحلة عمل إلى مشروع ({PlanBoundary})",
                "إضافة مرحلة إلى مشروع (مشاريع فرعه)"),
            ("EditStudyStage", $"تعديل مراحل العمل في المشروع وترتيبها وأوزانها ({PlanBoundary})",
                "تعديل مراحل المشروع وترتيبها وأوزانها (مشاريع فرعه)"),
            ("DeleteStudyStage", $"حذف مرحلة عمل لا مهام لها ({PlanBoundary})",
                "حذف مرحلة لا مهام لها (مشاريع فرعه)"),
            ("CloseStudyStage", $"إغلاق مرحلة مشروع أو إعادة فتحها بالترتيب ({PlanBoundary})",
                "إغلاق مرحلة مشروع أو إعادة فتحها (مشاريع فرعه، بالترتيب)"),
            ("CreateStudyTask", $"إضافة مهمة في مرحلة يتولاها قسمه لقسم مشارك أو مكتب منه أو عضو في الفريق ({PlanBoundary})",
                "إضافة مهمة في مرحلة مشروع من فرعه لقسم مشارك أو مكتب منه أو عضو في الفريق"),
            ("EditStudyTask", $"تعديل مهام المراحل التي يتولاها قسمه ({PlanBoundary})",
                "تعديل مهام مراحل المشاريع (مشاريع فرعه)"),
            ("DeleteStudyTask", $"حذف مهمة من مرحلة يتولاها قسمه ({PlanBoundary})",
                "حذف مهمة من مرحلة مشروع (مشاريع فرعه)")
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "ProjectStages",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "LinkedDocument",
                table: "ProjectStages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // الأعمدة الجديدة تُقرأ في دفعة لاحقة (لا في دفعة إضافتها)
            migrationBuilder.Sql("""
                -- 1) الاسم والمستند من النوع؛ مراحل المستندات باسم المستند الثابت (StudyRules.Name) ووزن 0
                UPDATE s SET
                    s.LinkedDocument = t.LinkedDocument,
                    s.Name = CASE t.LinkedDocument
                        WHEN 1 THEN N'طلب تجهيز الدراسة'
                        WHEN 2 THEN N'التكليف الداخلي'
                        WHEN 3 THEN N'إشعار الرد'
                        WHEN 4 THEN N'أمر البدء'
                        ELSE t.Name END
                FROM ProjectStages s
                JOIN StudyStageTypes t ON t.Id = s.StageTypeId;

                UPDATE ProjectStages SET Weight = 0 WHERE LinkedDocument <> 0;
                """);

            // فهارس النوع قبل إضافة مرحلة الديوان (فهرس (ProjectId, StageTypeId) الفريد)
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectStages_StudyStageTypes_StageTypeId",
                table: "ProjectStages");

            migrationBuilder.DropIndex(
                name: "IX_ProjectStages_ProjectId_StageTypeId",
                table: "ProjectStages");

            migrationBuilder.DropIndex(
                name: "IX_ProjectStages_StageTypeId",
                table: "ProjectStages");

            migrationBuilder.Sql("""
                -- 2) مرحلة معاملة الديوان: مكان مرحلة أمر البدء (أو بعد آخر مرحلة مستند)، من أول إرسال حتى الرد الأخير
                SELECT p.Id AS ProjectId, o.DiwanTransactionId AS TransactionId,
                    COALESCE(
                        (SELECT MIN(x.SortOrder) FROM ProjectStages x WHERE x.ProjectId = p.Id AND x.LinkedDocument = 4),
                        (SELECT MAX(x.SortOrder) + 1 FROM ProjectStages x WHERE x.ProjectId = p.Id AND x.LinkedDocument <> 0),
                        1) AS Position
                INTO #DiwanStages
                FROM StudyProjects p
                JOIN StudyStartOrders o ON o.Id = p.StartOrderId
                WHERE o.DiwanTransactionId IS NOT NULL
                  AND NOT EXISTS (SELECT 1 FROM ProjectStages x WHERE x.ProjectId = p.Id AND x.LinkedDocument = 5);

                UPDATE s SET s.SortOrder = s.SortOrder + 1
                FROM ProjectStages s
                JOIN #DiwanStages d ON d.ProjectId = s.ProjectId
                WHERE s.SortOrder >= d.Position;

                INSERT INTO ProjectStages (ProjectId, Name, LinkedDocument, ResponsibleDepartmentId, ClosedByUserId, SortOrder, Weight,
                    PlannedStartDate, PlannedEndDate, ActualStartDate, ActualEndDate, Status, ClosedAt, StageTypeId)
                SELECT d.ProjectId, N'معاملة الديوان', 5, NULL, p.CreatedByUserId, d.Position, 0,
                    st.StartDate, en.EndDate, st.StartDate, en.EndDate, 3, p.CreatedAt, 0
                FROM #DiwanStages d
                JOIN StudyProjects p ON p.Id = d.ProjectId
                JOIN StudyDiwanTransactions t ON t.Id = d.TransactionId
                CROSS APPLY (SELECT COALESCE((SELECT MIN(r.DispatchDate) FROM StudyDiwanRounds r WHERE r.TransactionId = t.Id),
                    t.DispatchDate) AS StartDate) st
                CROSS APPLY (SELECT CAST(COALESCE(t.ReplyDate, t.UpdatedAt, t.CreatedAt) AS date) AS ReplyDay) rd
                CROSS APPLY (SELECT CASE WHEN rd.ReplyDay < st.StartDate THEN st.StartDate ELSE rd.ReplyDay END AS EndDate) en;

                DROP TABLE #DiwanStages;
                """);

            migrationBuilder.DropColumn(
                name: "StageTypeId",
                table: "ProjectStages");

            migrationBuilder.DropTable(
                name: "StudyStageTypes");

            // 3) اسم فريد في المشروع: اسمان متطابقان بعد التحويل (نادر) يُميَّز الثاني برقمه
            migrationBuilder.Sql("""
                WITH d AS (
                    SELECT Id, Name, ROW_NUMBER() OVER (PARTITION BY ProjectId, Name ORDER BY SortOrder, Id) AS n
                    FROM ProjectStages)
                UPDATE d SET Name = LEFT(Name, 185) + N' (' + CAST(Id AS nvarchar(10)) + N')' WHERE n > 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectStages_ProjectId_Name",
                table: "ProjectStages",
                columns: new[] { "ProjectId", "Name" },
                unique: true);

            foreach (var (name, description, _) in Descriptions)
                migrationBuilder.Sql($"UPDATE Permissions SET Description = N'{description}' WHERE Name = N'{name}';");

            // 4) مراحل مشروع الفرع الجغرافي ومهامه يديرها التنسيق والارتباط: صلاحياتها لأدوار رؤسائه (من يملك التوقيع بصفته)
            migrationBuilder.Sql("""
                INSERT INTO RolePermissions (RoleId, PermissionId)
                SELECT DISTINCT rp.RoleId, t.Id
                FROM RolePermissions rp
                JOIN Permissions c ON c.Id = rp.PermissionId AND c.Name = N'SignStudyAsCoordination'
                CROSS JOIN Permissions t
                WHERE t.Name IN (N'CreateStudyStage', N'EditStudyStage', N'DeleteStudyStage', N'CloseStudyStage',
                                 N'CreateStudyTask', N'EditStudyTask', N'DeleteStudyTask')
                  AND NOT EXISTS (SELECT 1 FROM RolePermissions x WHERE x.RoleId = rp.RoleId AND x.PermissionId = t.Id);
                """);
        }

        /// <summary>
        /// يعيد جدول الأنواع: نوع لكل اسم مرحلة (مساره من مشروعه)، ومراحل الديوان بلا مهام تُحذف (لم تكن قبلاً).
        /// الصلاحيات الممنوحة لأدوار التنسيق تبقى (لا يُعرف ما كان قبلها).
        /// </summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProjectStages_ProjectId_Name",
                table: "ProjectStages");

            migrationBuilder.CreateTable(
                name: "StudyStageTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DefaultOrder = table.Column<int>(type: "int", nullable: false),
                    DefaultWeight = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    LinkedDocument = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    Track = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyStageTypes", x => x.Id);
                    table.CheckConstraint("CK_StudyStageTypes_Weight", "[DefaultWeight] >= 0 AND [DefaultWeight] <= 100");
                });

            migrationBuilder.AddColumn<int>(
                name: "StageTypeId",
                table: "ProjectStages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                DELETE s FROM ProjectStages s
                WHERE s.LinkedDocument = 5 AND NOT EXISTS (SELECT 1 FROM StageTasks t WHERE t.StageId = s.Id);
                UPDATE ProjectStages SET LinkedDocument = 0 WHERE LinkedDocument = 5;

                INSERT INTO StudyStageTypes (Name, DefaultOrder, DefaultWeight, LinkedDocument, Track, IsActive)
                SELECT LEFT(s.Name, 100), MIN(s.SortOrder), MAX(s.Weight), MAX(s.LinkedDocument), MIN(b.Track), CAST(1 AS bit)
                FROM ProjectStages s
                JOIN StudyProjects p ON p.Id = s.ProjectId
                JOIN StudyRequests r ON r.Id = p.RequestId
                JOIN StudyBranches b ON b.Id = r.StudyBranchId
                GROUP BY LEFT(s.Name, 100);

                UPDATE s SET s.StageTypeId = t.Id
                FROM ProjectStages s
                JOIN StudyStageTypes t ON t.Name = LEFT(s.Name, 100);
                """);

            migrationBuilder.DropColumn(
                name: "Name",
                table: "ProjectStages");

            migrationBuilder.DropColumn(
                name: "LinkedDocument",
                table: "ProjectStages");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectStages_ProjectId_StageTypeId",
                table: "ProjectStages",
                columns: new[] { "ProjectId", "StageTypeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectStages_StageTypeId",
                table: "ProjectStages",
                column: "StageTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyStageTypes_Name",
                table: "StudyStageTypes",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectStages_StudyStageTypes_StageTypeId",
                table: "ProjectStages",
                column: "StageTypeId",
                principalTable: "StudyStageTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            foreach (var (name, _, oldDescription) in Descriptions)
                migrationBuilder.Sql($"UPDATE Permissions SET Description = N'{oldDescription}' WHERE Name = N'{name}';");
        }
    }
}
