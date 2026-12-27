using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure.Migrations
{
    /// <summary>
    /// فرع الإشراف الهندسي — المرحلة 3: الاستلام. لجانه، وتقارير الجودة، والحصر الفعلي، ومطابقة الكشوف والمواد، ومحضراه المؤقت
    /// والنهائي، وتسليم الاستثمار، وغرامة التأخير، وتقييم المقاول (8 جداول)، والتوقيع الإلكتروني في SupervisionApprovals
    /// </summary>
    public partial class Engineering_Supervision_Stage3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionQuantityLines_Values",
                table: "SupervisionQuantityLines");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionDocuments_Milestone",
                table: "SupervisionDocuments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionDocuments_Cancelled",
                table: "SupervisionDocuments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionApprovals_OnePerson",
                table: "SupervisionApprovals");

            migrationBuilder.AddColumn<int>(
                name: "CheckedReferences",
                table: "SupervisionVisits",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "SurveyQuantity",
                table: "SupervisionQuantityLines",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SubmittedAt",
                table: "SupervisionDocuments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DecidedAt",
                table: "SupervisionApprovals",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Decision",
                table: "SupervisionApprovals",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DeductionAmount",
                table: "SupervisionApprovals",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "SupervisionApprovals",
                type: "int",
                nullable: false,
                defaultValue: 3);   // ما كُتب في المرحلة 2: أسماء على الورق

            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "SupervisionApprovals",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Role",
                table: "SupervisionApprovals",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SignatureId",
                table: "SupervisionApprovals",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SupervisionAcceptances",
                columns: table => new
                {
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    CommitteeDocumentId = table.Column<int>(type: "int", nullable: false),
                    InspectionDate = table.Column<DateTime>(type: "date", nullable: false),
                    Result = table.Column<int>(type: "int", nullable: false),
                    CommitteeNotes = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    WarrantyStart = table.Column<DateTime>(type: "date", nullable: true),
                    WarrantyEnd = table.Column<DateTime>(type: "date", nullable: true),
                    ClaimNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ClaimDate = table.Column<DateTime>(type: "date", nullable: true),
                    ContractorSignerName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    OwnerDelegateName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionAcceptances", x => x.DocumentId);
                    table.CheckConstraint("CK_SupervisionAcceptances_Warranty", "[WarrantyEnd] IS NULL OR ([WarrantyStart] IS NOT NULL AND [WarrantyEnd] >= [WarrantyStart])");
                    table.ForeignKey(
                        name: "FK_SupervisionAcceptances_SupervisionDocuments_CommitteeDocumentId",
                        column: x => x.CommitteeDocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionAcceptances_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionEvaluationCriteria",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AxisNumber = table.Column<int>(type: "int", nullable: false),
                    AxisTitle = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Text = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionEvaluationCriteria", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionEvaluations",
                columns: table => new
                {
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    SiteEngineerName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    SupervisingEngineerName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Recommendation = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionEvaluations", x => x.DocumentId);
                    table.ForeignKey(
                        name: "FK_SupervisionEvaluations_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionInvestmentHandovers",
                columns: table => new
                {
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    IsFinal = table.Column<bool>(type: "bit", nullable: false),
                    Works = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Condition = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DelivererName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DelivererTitle = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReceiverName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReceiverTitle = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionInvestmentHandovers", x => x.DocumentId);
                    table.ForeignKey(
                        name: "FK_SupervisionInvestmentHandovers_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionPenalties",
                columns: table => new
                {
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    DelayFrom = table.Column<DateTime>(type: "date", nullable: false),
                    DelayTo = table.Column<DateTime>(type: "date", nullable: false),
                    CalendarDays = table.Column<int>(type: "int", nullable: false),
                    FridayDays = table.Column<int>(type: "int", nullable: false),
                    JustifiedDays = table.Column<int>(type: "int", nullable: false),
                    DailyPercent = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: false),
                    DoublesEveryDays = table.Column<int>(type: "int", nullable: true),
                    CapPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    AppliedPercent = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: false),
                    ContractValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    StatementsTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    BaseAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionPenalties", x => x.DocumentId);
                    table.CheckConstraint("CK_SupervisionPenalties_Values", "[AppliedPercent] BETWEEN 0 AND [CapPercent] AND [FridayDays] >= 0 AND [JustifiedDays] >= 0 AND [CalendarDays] >= [FridayDays] + [JustifiedDays] AND [BaseAmount] >= 0 AND [Amount] >= 0");
                    table.ForeignKey(
                        name: "FK_SupervisionPenalties_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionPriceMatches",
                columns: table => new
                {
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    QuantityReportId = table.Column<int>(type: "int", nullable: false),
                    StatementsCount = table.Column<int>(type: "int", nullable: false),
                    FinalStatementNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    FinalStatementDate = table.Column<DateTime>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionPriceMatches", x => x.DocumentId);
                    table.CheckConstraint("CK_SupervisionPriceMatches_Statements", "[StatementsCount] >= 0");
                    table.ForeignKey(
                        name: "FK_SupervisionPriceMatches_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionPriceMatches_SupervisionQuantityReports_QuantityReportId",
                        column: x => x.QuantityReportId,
                        principalTable: "SupervisionQuantityReports",
                        principalColumn: "DocumentId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionEvaluationScores",
                columns: table => new
                {
                    EvaluationId = table.Column<int>(type: "int", nullable: false),
                    CriterionId = table.Column<int>(type: "int", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionEvaluationScores", x => new { x.EvaluationId, x.CriterionId });
                    table.CheckConstraint("CK_SupervisionEvaluationScores_Score", "[Score] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_SupervisionEvaluationScores_SupervisionEvaluationCriteria_CriterionId",
                        column: x => x.CriterionId,
                        principalTable: "SupervisionEvaluationCriteria",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionEvaluationScores_SupervisionEvaluations_EvaluationId",
                        column: x => x.EvaluationId,
                        principalTable: "SupervisionEvaluations",
                        principalColumn: "DocumentId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionPriceMatchLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MatchId = table.Column<int>(type: "int", nullable: false),
                    ContractItemId = table.Column<int>(type: "int", nullable: false),
                    StatementsQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    ApprovedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionPriceMatchLines", x => x.Id);
                    table.CheckConstraint("CK_SupervisionPriceMatchLines_Values", "[StatementsQuantity] >= 0 AND [ApprovedQuantity] >= 0 AND [UnitPrice] >= 0");
                    table.ForeignKey(
                        name: "FK_SupervisionPriceMatchLines_SupervisionContractItems_ContractItemId",
                        column: x => x.ContractItemId,
                        principalTable: "SupervisionContractItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionPriceMatchLines_SupervisionPriceMatches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "SupervisionPriceMatches",
                        principalColumn: "DocumentId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "SupervisionEvaluationCriteria",
                columns: new[] { "Id", "AxisNumber", "AxisTitle", "IsActive", "SortOrder", "Text" },
                values: new object[,]
                {
                    { 1, 1, "جودة التنفيذ الفني", true, 1, "الالتزام بالمخططات / المواصفات الفنية" },
                    { 2, 1, "جودة التنفيذ الفني", true, 2, "جودة التشطيبات / دقة التنفيذ" },
                    { 3, 1, "جودة التنفيذ الفني", true, 3, "معالجة الملاحظات الفنية / العيوب" },
                    { 4, 1, "جودة التنفيذ الفني", true, 4, "الالتزام بدفاتر الشروط العامة والخاصة" },
                    { 5, 2, "سرعة الإنجاز والالتزام بالبرنامج الزمني", true, 5, "الالتزام بالبرنامج الزمني المعتمد" },
                    { 6, 2, "سرعة الإنجاز والالتزام بالبرنامج الزمني", true, 6, "سرعة الاستجابة لتسريع الأعمال عند الطلب" },
                    { 7, 2, "سرعة الإنجاز والالتزام بالبرنامج الزمني", true, 7, "إدارة التأخيرات ومعالجتها" },
                    { 8, 3, "تنظيم العمل وإدارة الكشوف", true, 8, "دقة تنظيم كشوف الكميات / المستخلصات" },
                    { 9, 3, "تنظيم العمل وإدارة الكشوف", true, 9, "التزامه بالدورات المستندية / الاعتمادات" },
                    { 10, 3, "تنظيم العمل وإدارة الكشوف", true, 10, "وضوح التقارير والمتابعة" },
                    { 11, 4, "متابعة المواد وإدارة المستودعات", true, 11, "مطابقة المواد (الموردة) للمواصفات المعتمدة" },
                    { 12, 4, "متابعة المواد وإدارة المستودعات", true, 12, "تنظيم التخزين والحفاظ على المواد" },
                    { 13, 4, "متابعة المواد وإدارة المستودعات", true, 13, "التنسيق لتأمين المواد" },
                    { 14, 5, "المرونة والتعاون مع جهاز الإشراف", true, 14, "الاستجابة لتعليمات مهندس الموقع" },
                    { 15, 5, "المرونة والتعاون مع جهاز الإشراف", true, 15, "التعاون مع المهندس مشرف القطاع" },
                    { 16, 5, "المرونة والتعاون مع جهاز الإشراف", true, 16, "حل الخلافات الفنية بروح مهنية" },
                    { 17, 6, "الملاءة المالية", true, 17, "القدرة على تمويل الأعمال دون تعثر" },
                    { 18, 6, "الملاءة المالية", true, 18, "انتظام دفع مستحقات العمال والموردين" },
                    { 19, 6, "الملاءة المالية", true, 19, "عدم التسبب بتوقف الأعمال لأسباب مالية" },
                    { 20, 7, "الأمانة وكفاءة الفريق", true, 20, "الأمانة في الكشوف والكميات" },
                    { 21, 7, "الأمانة وكفاءة الفريق", true, 21, "الالتزام الأخلاقي والتعاقدي" },
                    { 22, 7, "الأمانة وكفاءة الفريق", true, 22, "كفاءة الفريق الفني" },
                    { 23, 8, "المساحات ودفاتر المساحة", true, 23, "التزام المقاول في إعداد دفتر المساحة" },
                    { 24, 8, "المساحات ودفاتر المساحة", true, 24, "الكميات المرفوعة مطابقة للواقع" },
                    { 25, 8, "المساحات ودفاتر المساحة", true, 25, "اتفاق المقاول مع الورشات محددة مسبقاً" },
                    { 26, 9, "إدارة السلامة والصحة المهنية", true, 26, "الالتزام بأدوات ومعدات السلامة" },
                    { 27, 9, "إدارة السلامة والصحة المهنية", true, 27, "الالتزام بخطة السلامة والصحة المهنية" },
                    { 28, 10, "إدارة التكاليف والتغييرات", true, 28, "إدارة التغييرات والمطالبات" },
                    { 29, 10, "إدارة التكاليف والتغييرات", true, 29, "إدارة التكاليف الإضافية" }
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionQuantityLines_Values",
                table: "SupervisionQuantityLines",
                sql: "([ExecutionQuantity] IS NOT NULL OR [SupervisionQuantity] IS NOT NULL OR [ContractorQuantity] IS NOT NULL OR [SurveyQuantity] IS NOT NULL) AND ([ExecutionQuantity] IS NULL OR [ExecutionQuantity] >= 0) AND ([SupervisionQuantity] IS NULL OR [SupervisionQuantity] >= 0) AND ([ContractorQuantity] IS NULL OR [ContractorQuantity] >= 0) AND ([SurveyQuantity] IS NULL OR [SurveyQuantity] >= 0)");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionDocuments_Milestone",
                table: "SupervisionDocuments",
                columns: new[] { "ContractId", "Kind" },
                unique: true,
                filter: "[Status] = 3 AND [Kind] IN (3, 8, 45, 48) AND [EffectiveDate] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionDocuments_Penalty",
                table: "SupervisionDocuments",
                column: "ContractId",
                unique: true,
                filter: "[Kind] = 23");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionDocuments_Reason",
                table: "SupervisionDocuments",
                sql: "[Status] NOT IN (4, 5) OR [StatusReason] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionApprovals_DocumentId_Role",
                table: "SupervisionApprovals",
                columns: new[] { "DocumentId", "Role" },
                unique: true,
                filter: "[Role] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionApprovals_DocumentId_UserId",
                table: "SupervisionApprovals",
                columns: new[] { "DocumentId", "UserId" },
                unique: true,
                filter: "[Kind] = 2");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionApprovals_Pending",
                table: "SupervisionApprovals",
                column: "DocumentId",
                filter: "[Decision] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionApprovals_SignatureId",
                table: "SupervisionApprovals",
                column: "SignatureId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionApprovals_Decision",
                table: "SupervisionApprovals",
                sql: "([Decision] IS NULL OR [Decision] = 1 OR ([UserId] IS NOT NULL AND [DecidedAt] IS NOT NULL)) AND ([Decision] IS NULL OR [Decision] <> 4 OR [Note] IS NOT NULL) AND ([DeductionAmount] IS NULL OR [DeductionAmount] >= 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionApprovals_Kind",
                table: "SupervisionApprovals",
                sql: "([Kind] = 1 AND [Role] IS NOT NULL AND [PersonName] IS NULL AND [Decision] IS NOT NULL) OR ([Kind] = 2 AND [Role] IS NULL AND [UserId] IS NOT NULL AND [PersonName] IS NULL AND [Decision] IS NOT NULL) OR ([Kind] = 3 AND [Role] IS NULL AND [Decision] IS NULL AND [SignatureId] IS NULL AND (CASE WHEN [UserId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [PersonName] IS NULL THEN 0 ELSE 1 END) = 1)");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionAcceptances_CommitteeDocumentId",
                table: "SupervisionAcceptances",
                column: "CommitteeDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionEvaluationScores_CriterionId",
                table: "SupervisionEvaluationScores",
                column: "CriterionId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionPriceMatches_QuantityReportId",
                table: "SupervisionPriceMatches",
                column: "QuantityReportId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionPriceMatchLines_ContractItemId",
                table: "SupervisionPriceMatchLines",
                column: "ContractItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionPriceMatchLines_MatchId_ContractItemId",
                table: "SupervisionPriceMatchLines",
                columns: new[] { "MatchId", "ContractItemId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_SupervisionApprovals_UserSignatures_SignatureId",
                table: "SupervisionApprovals",
                column: "SignatureId",
                principalTable: "UserSignatures",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // أوصاف صلاحيات المرحلة 2 التي زاد عليها ما أضافته هذه المرحلة (البذّار لا يحدّث الأوصاف)
            migrationBuilder.Sql(@"
UPDATE Permissions SET Description = N'تعديل عقد قيد الإعداد وبنوده، ومرفقات العقود، واستلام تنبيهات مدة العقد ومباشرته وانتهاء أعماله ونتيجة استلامه حين لا متابع للمشروع (مشاريع فرعه)' WHERE Name = N'EditSupervisionContract';
UPDATE Permissions SET Description = N'الإفراج عن كفالة أو مصادرتها أو التراجع عن القرار، بتاريخه وسببه، واستلام إشعار استلام العقد نهائياً (مشاريع فرعه)' WHERE Name = N'DecideSupervisionGuarantee';
UPDATE Permissions SET Description = N'عرض وثائق الإشراف: لجان التنفيذ والاستلام واستلام المواقع وأوامر المباشرة وكتب انتهاء الأعمال وكتب الأرشيف (مشاريع فرعه)' WHERE Name = N'ViewSupervisionDocuments';
UPDATE Permissions SET Description = N'إضافة مسودة وثيقة إشراف، ومنها قرارات لجان الاستلام (مشاريع فرعه)' WHERE Name = N'CreateSupervisionDocument';
UPDATE Permissions SET Description = N'تعديل مسودة وثيقة إشراف، ومرفقات الوثائق، وإرسال قرارات لجان الاستلام للتوقيع (مشاريع فرعه)' WHERE Name = N'EditSupervisionDocument';
UPDATE Permissions SET Description = N'أرشفة وثيقة موقّعة من أي نوع يراه وتثبيت أثرها على العقد (المباشرة وانتهاء الأعمال والكميات والاستلام)، وإعادتها إلى مسودة بسبب ولو كانت بانتظار التواقيع (مشاريع فرعه)' WHERE Name = N'ArchiveSupervisionDocument';
UPDATE Permissions SET Description = N'عرض محاضر حصر الكميات والحصر الفعلي للاستلام وملخص المنفَّذ من بنود العقود وقيمته، واستلام تنبيه بلوغ الكميات 80% حين لا متابع للمشروع (مشاريع فرعه)' WHERE Name = N'ViewSupervisionQuantities';
UPDATE Permissions SET Description = N'إضافة محضر حصر كميات أو حصر فعلي للاستلام، واستلام إشعار تشكيل لجنة الاستلام (مشاريع فرعه)' WHERE Name = N'CreateSupervisionQuantityReport';
UPDATE Permissions SET Description = N'تعديل مسودة محضر حصر واستيراد بنوده من Excel، ومرفقاته، وإرسال الحصر الفعلي للتوقيع (مشاريع فرعه)' WHERE Name = N'EditSupervisionQuantityReport';
UPDATE Permissions SET Description = N'عرض تقارير مطابقة مواد المستودع، ومنها مطابقة الاستلام، وأسعار فروقها (مشاريع فرعه)' WHERE Name = N'ViewSupervisionMaterials';
UPDATE Permissions SET Description = N'إضافة تقرير مطابقة مواد أو مطابقة مواد للاستلام، واستلام إشعار تشكيل لجنة الاستلام (مشاريع فرعه)' WHERE Name = N'CreateSupervisionMaterialReport';
UPDATE Permissions SET Description = N'تعديل مسودة تقرير مطابقة مواد واستيراد موادها من Excel، ومرفقاته، وإرسال مطابقة الاستلام للتوقيع (مشاريع فرعه)' WHERE Name = N'EditSupervisionMaterialReport';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // ما أدخلته المرحلة 3 في جداول المرحلتين قبلها: وثائق الاستلام (ملفاتها يزيلها المنظّف) وملاحظاتها ومتابعاتها، وأثرها على
            // العقود، وسجلها وإشعاراتها وأرقامها وصلاحياتها
            migrationBuilder.Sql(@"
SELECT Id INTO #Stage3 FROM SupervisionDocuments WHERE Kind IN (23, 24) OR Kind BETWEEN 40 AND 48;
SELECT Id INTO #Stage3Findings FROM SupervisionFindings WHERE OpenedInDocumentId IN (SELECT Id FROM #Stage3);
UPDATE SupervisionVisitChecks SET FindingId = NULL WHERE FindingId IN (SELECT Id FROM #Stage3Findings);
DELETE FROM SupervisionFindings WHERE Id IN (SELECT Id FROM #Stage3Findings);
UPDATE SupervisionFindings SET Status = 1, ClosedInDocumentId = NULL WHERE ClosedInDocumentId IN (SELECT Id FROM #Stage3);
DELETE FROM SupervisionFindingFollowUps WHERE DocumentId IN (SELECT Id FROM #Stage3);
UPDATE SupervisionMaterialReports SET QuantityReportId = NULL WHERE QuantityReportId IN (SELECT Id FROM #Stage3);
DELETE FROM SupervisionAcceptances;
DELETE FROM SupervisionPriceMatches;
DELETE FROM SupervisionActivityLogs WHERE EntityType = 9 AND EntityId IN (SELECT Id FROM #Stage3);
DELETE FROM SupervisionDocuments WHERE Id IN (SELECT Id FROM #Stage3);
UPDATE SupervisionContracts SET Status = 5 WHERE Status IN (6, 7);
UPDATE SupervisionContracts SET WarrantyStart = NULL, WarrantyEnd = NULL, WarrantyAlertAt = NULL;
DELETE FROM SupervisionNumberSequences WHERE DocumentKind IN (23, 24) OR DocumentKind BETWEEN 40 AND 48;
DELETE FROM Notifications WHERE Type BETWEEN 45 AND 48;
DELETE FROM Permissions WHERE Name IN (
    N'ViewSupervisionQualityReports', N'CreateSupervisionQualityReport', N'EditSupervisionQualityReport', N'DeleteSupervisionQualityReport',
    N'ViewSupervisionPriceMatches', N'CreateSupervisionPriceMatch', N'EditSupervisionPriceMatch', N'DeleteSupervisionPriceMatch',
    N'ViewSupervisionAcceptances', N'CreateSupervisionAcceptance', N'EditSupervisionAcceptance', N'DeleteSupervisionAcceptance',
    N'ViewSupervisionPenalties', N'CreateSupervisionPenalty', N'EditSupervisionPenalty', N'DeleteSupervisionPenalty',
    N'ViewSupervisionEvaluations', N'CreateSupervisionEvaluation', N'EditSupervisionEvaluation', N'DeleteSupervisionEvaluation',
    N'SignSupervisionAsBranchHead', N'SignSupervisionAsQualityControl', N'SignSupervisionAsSurvey', N'SignSupervisionAsPricing',
    N'SignSupervisionAsWarehouses', N'SignSupervisionAsFinance', N'SignSupervisionAsContracts', N'SignSupervisionAsProjectManagement',
    N'SignSupervisionAsMember');
UPDATE Permissions SET Description = N'تعديل عقد قيد الإعداد وبنوده، ومرفقات العقود، واستلام تنبيهات مدة العقد ومباشرته وانتهائه حين لا متابع للمشروع (مشاريع فرعه)' WHERE Name = N'EditSupervisionContract';
UPDATE Permissions SET Description = N'الإفراج عن كفالة أو مصادرتها أو التراجع عن القرار، بتاريخه وسببه (مشاريع فرعه)' WHERE Name = N'DecideSupervisionGuarantee';
UPDATE Permissions SET Description = N'عرض وثائق الإشراف: لجان التنفيذ واستلام المواقع وأوامر المباشرة وكتب انتهاء الأعمال وكتب الأرشيف (مشاريع فرعه)' WHERE Name = N'ViewSupervisionDocuments';
UPDATE Permissions SET Description = N'إضافة مسودة وثيقة إشراف (مشاريع فرعه)' WHERE Name = N'CreateSupervisionDocument';
UPDATE Permissions SET Description = N'تعديل مسودة وثيقة إشراف، ومرفقات الوثائق (مشاريع فرعه)' WHERE Name = N'EditSupervisionDocument';
UPDATE Permissions SET Description = N'أرشفة وثيقة موقّعة من أي نوع يراه وتثبيت أثرها على العقد (المباشرة وانتهاء الأعمال والكميات)، وإعادتها إلى مسودة بسبب (مشاريع فرعه)' WHERE Name = N'ArchiveSupervisionDocument';
UPDATE Permissions SET Description = N'عرض محاضر حصر الكميات وملخص المنفَّذ من بنود العقود وقيمته، واستلام تنبيه بلوغ الكميات 80% حين لا متابع للمشروع (مشاريع فرعه)' WHERE Name = N'ViewSupervisionQuantities';
UPDATE Permissions SET Description = N'إضافة محضر حصر كميات (مشاريع فرعه)' WHERE Name = N'CreateSupervisionQuantityReport';
UPDATE Permissions SET Description = N'تعديل مسودة محضر حصر واستيراد بنوده من Excel، ومرفقاته (مشاريع فرعه)' WHERE Name = N'EditSupervisionQuantityReport';
UPDATE Permissions SET Description = N'عرض تقارير مطابقة مواد المستودع وأسعار فروقها (مشاريع فرعه)' WHERE Name = N'ViewSupervisionMaterials';
UPDATE Permissions SET Description = N'إضافة تقرير مطابقة مواد (مشاريع فرعه)' WHERE Name = N'CreateSupervisionMaterialReport';
UPDATE Permissions SET Description = N'تعديل مسودة تقرير مطابقة مواد واستيراد موادها من Excel، ومرفقاته (مشاريع فرعه)' WHERE Name = N'EditSupervisionMaterialReport';");

            migrationBuilder.DropForeignKey(
                name: "FK_SupervisionApprovals_UserSignatures_SignatureId",
                table: "SupervisionApprovals");

            migrationBuilder.DropTable(
                name: "SupervisionAcceptances");

            migrationBuilder.DropTable(
                name: "SupervisionEvaluationScores");

            migrationBuilder.DropTable(
                name: "SupervisionInvestmentHandovers");

            migrationBuilder.DropTable(
                name: "SupervisionPenalties");

            migrationBuilder.DropTable(
                name: "SupervisionPriceMatchLines");

            migrationBuilder.DropTable(
                name: "SupervisionEvaluationCriteria");

            migrationBuilder.DropTable(
                name: "SupervisionEvaluations");

            migrationBuilder.DropTable(
                name: "SupervisionPriceMatches");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionQuantityLines_Values",
                table: "SupervisionQuantityLines");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionDocuments_Milestone",
                table: "SupervisionDocuments");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionDocuments_Penalty",
                table: "SupervisionDocuments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionDocuments_Reason",
                table: "SupervisionDocuments");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionApprovals_DocumentId_Role",
                table: "SupervisionApprovals");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionApprovals_DocumentId_UserId",
                table: "SupervisionApprovals");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionApprovals_Pending",
                table: "SupervisionApprovals");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionApprovals_SignatureId",
                table: "SupervisionApprovals");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionApprovals_Decision",
                table: "SupervisionApprovals");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionApprovals_Kind",
                table: "SupervisionApprovals");

            migrationBuilder.DropColumn(
                name: "CheckedReferences",
                table: "SupervisionVisits");

            migrationBuilder.DropColumn(
                name: "SurveyQuantity",
                table: "SupervisionQuantityLines");

            migrationBuilder.DropColumn(
                name: "SubmittedAt",
                table: "SupervisionDocuments");

            migrationBuilder.DropColumn(
                name: "DecidedAt",
                table: "SupervisionApprovals");

            migrationBuilder.DropColumn(
                name: "Decision",
                table: "SupervisionApprovals");

            migrationBuilder.DropColumn(
                name: "DeductionAmount",
                table: "SupervisionApprovals");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "SupervisionApprovals");

            migrationBuilder.DropColumn(
                name: "Note",
                table: "SupervisionApprovals");

            migrationBuilder.DropColumn(
                name: "Role",
                table: "SupervisionApprovals");

            migrationBuilder.DropColumn(
                name: "SignatureId",
                table: "SupervisionApprovals");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionQuantityLines_Values",
                table: "SupervisionQuantityLines",
                sql: "([ExecutionQuantity] IS NOT NULL OR [SupervisionQuantity] IS NOT NULL OR [ContractorQuantity] IS NOT NULL) AND ([ExecutionQuantity] IS NULL OR [ExecutionQuantity] >= 0) AND ([SupervisionQuantity] IS NULL OR [SupervisionQuantity] >= 0) AND ([ContractorQuantity] IS NULL OR [ContractorQuantity] >= 0)");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionDocuments_Milestone",
                table: "SupervisionDocuments",
                columns: new[] { "ContractId", "Kind" },
                unique: true,
                filter: "[Status] = 3 AND [Kind] IN (3, 8)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionDocuments_Cancelled",
                table: "SupervisionDocuments",
                sql: "[Status] <> 5 OR [StatusReason] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionApprovals_OnePerson",
                table: "SupervisionApprovals",
                sql: "(CASE WHEN [UserId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [PersonName] IS NULL THEN 0 ELSE 1 END) = 1");
        }
    }
}
