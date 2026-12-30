using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Supervision_Contract_Changes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionContractItems_Values",
                table: "SupervisionContractItems");

            migrationBuilder.AddColumn<int>(
                name: "ChangeDocumentId",
                table: "SupervisionDocuments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ChangeDecreases",
                table: "SupervisionContracts",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ChangeIncreases",
                table: "SupervisionContracts",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ChangesValue",
                table: "SupervisionContracts",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "ExtensionDays",
                table: "SupervisionContracts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "JustifiedDays",
                table: "SupervisionContracts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "QuantityChange",
                table: "SupervisionContractItems",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "SupervisionContractChanges",
                columns: table => new
                {
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: true),
                    RequestedBy = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ValueChange = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ExtensionDays = table.Column<int>(type: "int", nullable: false),
                    JustifiedDays = table.Column<int>(type: "int", nullable: false),
                    ExceptionalDecision = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ExceptionalReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ValueBefore = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DurationBefore = table.Column<int>(type: "int", nullable: false),
                    IncreasesAfter = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DecreasesAfter = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionContractChanges", x => x.DocumentId);
                    table.CheckConstraint("CK_SupervisionContractChanges_Days", "[JustifiedDays] >= 0 AND ([ExtensionDays] = 0 OR [JustifiedDays] = 0)");
                    table.CheckConstraint("CK_SupervisionContractChanges_Exception", "([ExceptionalDecision] IS NULL AND [ExceptionalReason] IS NULL) OR ([ExceptionalDecision] IS NOT NULL AND [ExceptionalReason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_SupervisionContractChanges_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionWarnings",
                columns: table => new
                {
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<int>(type: "int", nullable: false),
                    RequiredAction = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Deadline = table.Column<DateTime>(type: "date", nullable: false),
                    DeadlineNotifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionWarnings", x => x.DocumentId);
                    table.ForeignKey(
                        name: "FK_SupervisionWarnings_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionContractChangeLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChangeId = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    ContractItemId = table.Column<int>(type: "int", nullable: true),
                    BoqItemId = table.Column<int>(type: "int", nullable: true),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Unit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    QuantityChange = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    QuantityBefore = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PriceReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionContractChangeLines", x => x.Id);
                    table.CheckConstraint("CK_SupervisionContractChangeLines_Item", "([Description] IS NULL AND [Unit] IS NULL AND [BoqItemId] IS NULL AND [ContractItemId] IS NOT NULL) OR ([Description] IS NOT NULL AND [Unit] IS NOT NULL AND [PriceReason] IS NOT NULL AND [QuantityChange] > 0)");
                    table.CheckConstraint("CK_SupervisionContractChangeLines_Values", "[QuantityChange] <> 0 AND [QuantityBefore] >= 0 AND [UnitPrice] >= 0");
                    table.ForeignKey(
                        name: "FK_SupervisionContractChangeLines_SupervisionBoqItems_BoqItemId",
                        column: x => x.BoqItemId,
                        principalTable: "SupervisionBoqItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionContractChangeLines_SupervisionContractChanges_ChangeId",
                        column: x => x.ChangeId,
                        principalTable: "SupervisionContractChanges",
                        principalColumn: "DocumentId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionContractChangeLines_SupervisionContractItems_ContractItemId",
                        column: x => x.ContractItemId,
                        principalTable: "SupervisionContractItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionDocuments_Annex",
                table: "SupervisionDocuments",
                column: "ChangeDocumentId",
                unique: true,
                filter: "[ChangeDocumentId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionDocuments_Annex",
                table: "SupervisionDocuments",
                sql: "([Kind] = 21 AND [ChangeDocumentId] IS NOT NULL) OR ([Kind] <> 21 AND [ChangeDocumentId] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionContracts_Changes",
                table: "SupervisionContracts",
                sql: "[Value] + [ChangesValue] >= 0 AND [DurationDays] + [ExtensionDays] > 0 AND [JustifiedDays] >= 0 AND [ChangeIncreases] >= 0 AND [ChangeDecreases] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionContractItems_Values",
                table: "SupervisionContractItems",
                sql: "[Quantity] >= 0 AND [UnitPrice] >= 0 AND [Quantity] + [QuantityChange] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContractChangeLines_BoqItemId",
                table: "SupervisionContractChangeLines",
                column: "BoqItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContractChangeLines_ChangeId_ContractItemId",
                table: "SupervisionContractChangeLines",
                columns: new[] { "ChangeId", "ContractItemId" },
                unique: true,
                filter: "[ContractItemId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContractChangeLines_ContractItemId",
                table: "SupervisionContractChangeLines",
                column: "ContractItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_SupervisionDocuments_SupervisionContractChanges_ChangeDocumentId",
                table: "SupervisionDocuments",
                column: "ChangeDocumentId",
                principalTable: "SupervisionContractChanges",
                principalColumn: "DocumentId",
                onDelete: ReferentialAction.Restrict);

            // الصلاحيات الجديدة يضيفها الـ seeder، ولا يعدّل وصفاً موجوداً
            migrationBuilder.Sql(@"
UPDATE Permissions SET Description = N'سحب تقرير المقاولين بلا أرقامهم الوطنية وهواتفهم (السجل مشترك، وأرقام عروضهم وعقودهم من فرعه)؛ والغرامات والإنذارات والتقييم لمن يراها' WHERE Name = N'ExportSupervisionContractorsReport';
UPDATE Permissions SET Description = N'رؤية الأسعار التقديرية في جدول الكميات وبجانب بنود أوامر التغيير الجديدة، والكلفة التقديرية لعمليات التعاقد (مشاريع فرعه)' WHERE Name = N'ViewSupervisionEstimatedPrices';
UPDATE Permissions SET Description = N'حذف نسخة من جدول الكميات لا بنود عقد ولا أمر تغيير ولا عملية تعاقد مربوطة بها (مشاريع فرعه)' WHERE Name = N'DeleteSupervisionBoq';
UPDATE Permissions SET Description = N'أرشفة وثيقة موقّعة من أي نوع يراه وتثبيت أثرها على العقد (المباشرة وانتهاء الأعمال والكميات وأوامر التغيير والاستلام) أو على عملية التعاقد (نتائج الفض والترسية)، وإعادتها إلى مسودة بسبب ولو كانت بانتظار التواقيع (مشاريع فرعه)' WHERE Name = N'ArchiveSupervisionDocument';
UPDATE Permissions SET Description = N'توقيع وثائق التعاقد وأوامر التغيير والإنذارات والاستلام والغرامات والتقييمات بصفة رئيس الفرع، بعد من قبله (مشاريع فرعه)' WHERE Name = N'SignSupervisionAsBranchHead';
UPDATE Permissions SET Description = N'توقيع محاضر الفض وكتب الترسية وإخطاراتها وأوامر التغيير وملاحق العقود والإنذارات وكتب الغرامة ومخالصة الاستلام المؤقت بصفة العقود (مشاريع فرعه)' WHERE Name = N'SignSupervisionAsContracts';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // الأوامر وملاحقها والإنذارات بمرفقاتها (ملفاتها يزيلها المنظّف) وسجلها وإشعاراتها وأرقامها وصلاحياتها. العقود تعود إلى قيمها
            // ومددها الأصلية، ويبقى فيها ما أضافته الأوامر من بنود بكمية صفر (قد تكون محاضر الحصر كتبت عليها)
            migrationBuilder.Sql(@"
DELETE FROM SupervisionActivityLogs WHERE EntityType = 9 AND EntityId IN (SELECT Id FROM SupervisionDocuments WHERE Kind BETWEEN 20 AND 22);
DELETE FROM Notifications WHERE Type = 52 OR (RelatedEntityType = 'SupervisionDocument' AND RelatedEntityId IN (SELECT Id FROM SupervisionDocuments WHERE Kind BETWEEN 20 AND 22));
DELETE FROM SupervisionDocuments WHERE Kind = 21;
DELETE FROM SupervisionDocuments WHERE Kind IN (20, 22);
DELETE FROM SupervisionNumberSequences WHERE DocumentKind BETWEEN 20 AND 22;
DELETE FROM Permissions WHERE Name IN (
    N'ExportSupervisionChangesReport', N'ExportSupervisionWarningsReport', N'ViewSupervisionContractChanges',
    N'CreateSupervisionContractChange', N'EditSupervisionContractChange', N'DeleteSupervisionContractChange',
    N'ViewSupervisionWarnings', N'CreateSupervisionWarning', N'EditSupervisionWarning',
    N'DeleteSupervisionWarning');
UPDATE Permissions SET Description = N'سحب تقرير المقاولين بلا أرقامهم الوطنية وهواتفهم (السجل مشترك، وأرقام عروضهم وعقودهم من فرعه)؛ والغرامات والتقييم لمن يراهما' WHERE Name = N'ExportSupervisionContractorsReport';
UPDATE Permissions SET Description = N'رؤية الأسعار التقديرية في جدول الكميات والكلفة التقديرية لعمليات التعاقد (مشاريع فرعه)' WHERE Name = N'ViewSupervisionEstimatedPrices';
UPDATE Permissions SET Description = N'حذف نسخة من جدول الكميات لا بنود عقد ولا عملية تعاقد مربوطة بها (مشاريع فرعه)' WHERE Name = N'DeleteSupervisionBoq';
UPDATE Permissions SET Description = N'أرشفة وثيقة موقّعة من أي نوع يراه وتثبيت أثرها على العقد (المباشرة وانتهاء الأعمال والكميات والاستلام) أو على عملية التعاقد (نتائج الفض والترسية)، وإعادتها إلى مسودة بسبب ولو كانت بانتظار التواقيع (مشاريع فرعه)' WHERE Name = N'ArchiveSupervisionDocument';
UPDATE Permissions SET Description = N'توقيع وثائق التعاقد والاستلام والغرامات والتقييمات بصفة رئيس الفرع، بعد من قبله (مشاريع فرعه)' WHERE Name = N'SignSupervisionAsBranchHead';
UPDATE Permissions SET Description = N'توقيع محاضر الفض وكتب الترسية وإخطاراتها وكتب الغرامة ومخالصة الاستلام المؤقت بصفة العقود (مشاريع فرعه)' WHERE Name = N'SignSupervisionAsContracts';");

            migrationBuilder.DropForeignKey(
                name: "FK_SupervisionDocuments_SupervisionContractChanges_ChangeDocumentId",
                table: "SupervisionDocuments");

            migrationBuilder.DropTable(
                name: "SupervisionContractChangeLines");

            migrationBuilder.DropTable(
                name: "SupervisionWarnings");

            migrationBuilder.DropTable(
                name: "SupervisionContractChanges");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionDocuments_Annex",
                table: "SupervisionDocuments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionDocuments_Annex",
                table: "SupervisionDocuments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionContracts_Changes",
                table: "SupervisionContracts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionContractItems_Values",
                table: "SupervisionContractItems");

            migrationBuilder.DropColumn(
                name: "ChangeDocumentId",
                table: "SupervisionDocuments");

            migrationBuilder.DropColumn(
                name: "ChangeDecreases",
                table: "SupervisionContracts");

            migrationBuilder.DropColumn(
                name: "ChangeIncreases",
                table: "SupervisionContracts");

            migrationBuilder.DropColumn(
                name: "ChangesValue",
                table: "SupervisionContracts");

            migrationBuilder.DropColumn(
                name: "ExtensionDays",
                table: "SupervisionContracts");

            migrationBuilder.DropColumn(
                name: "JustifiedDays",
                table: "SupervisionContracts");

            migrationBuilder.DropColumn(
                name: "QuantityChange",
                table: "SupervisionContractItems");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionContractItems_Values",
                table: "SupervisionContractItems",
                sql: "[Quantity] >= 0 AND [UnitPrice] >= 0");
        }
    }
}
