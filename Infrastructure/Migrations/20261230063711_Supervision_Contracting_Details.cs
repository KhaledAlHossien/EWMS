using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Supervision_Contracting_Details : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionSettings_Days",
                table: "SupervisionSettings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionDocuments_Owner",
                table: "SupervisionDocuments");

            migrationBuilder.AddColumn<string>(
                name: "InquiryContact",
                table: "SupervisionTenders",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReadyAt",
                table: "SupervisionTenders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Scope",
                table: "SupervisionTenders",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SigningAlertAt",
                table: "SupervisionTenders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ContractorStartDays",
                table: "SupervisionSettings",
                type: "int",
                nullable: false,
                defaultValue: 7);

            migrationBuilder.AddColumn<int>(
                name: "AwardDocumentId",
                table: "SupervisionDocuments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StepAlertAt",
                table: "SupervisionContracts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SupervisionTenderSessionResults",
                columns: table => new
                {
                    SessionDocumentId = table.Column<int>(type: "int", nullable: false),
                    BidId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ExclusionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DocsScore = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: true),
                    TechnicalScore = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: true),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    DurationDays = table.Column<int>(type: "int", nullable: true),
                    Rank = table.Column<int>(type: "int", nullable: true),
                    TechnicalPercent = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: true),
                    FinancialPercent = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: true),
                    FinalPercent = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: true),
                    GuaranteeHeld = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    GuaranteeExempt = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionTenderSessionResults", x => new { x.SessionDocumentId, x.BidId });
                    table.ForeignKey(
                        name: "FK_SupervisionTenderSessionResults_SupervisionBids_BidId",
                        column: x => x.BidId,
                        principalTable: "SupervisionBids",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionTenderSessionResults_SupervisionTenderSessions_SessionDocumentId",
                        column: x => x.SessionDocumentId,
                        principalTable: "SupervisionTenderSessions",
                        principalColumn: "DocumentId",
                        onDelete: ReferentialAction.Cascade);
                });

            // المسودات المكتملة (SupervisionTenderRules.ApprovalProblem) بانتظار الاعتماد منذ آخر تعديل لها؛ وكل إخطار مربوط بآخر كتاب
            // ترسية أُرشف قبله في عمليته. ‏EXEC ليصح في سكربت واحد. (نتائج المحاضر المؤرشفة يكتبها DbSeeder: رتبها تُحسب في الكود)
            migrationBuilder.Sql(@"EXEC(N'UPDATE t SET [ReadyAt] = COALESCE(t.[UpdatedAt], t.[StatusSince]) FROM [SupervisionTenders] t WHERE t.[Status] = 1 AND (
                (t.[Path] = 1 AND t.[Justification] IS NOT NULL)
                OR (t.[Path] <> 1 AND t.[BudgetLine] IS NOT NULL AND t.[ReservationNumber] IS NOT NULL
                    AND (SELECT SUM(c.[MaxScore]) FROM [SupervisionTenderCriteria] c WHERE c.[TenderId] = t.[Id] AND c.[Phase] = 1) >= t.[DocsPassScore]
                    AND (t.[Path] <> 3 OR (SELECT SUM(c.[MaxScore]) FROM [SupervisionTenderCriteria] c WHERE c.[TenderId] = t.[Id] AND c.[Phase] = 2) >= COALESCE(t.[TechnicalPassScore], 0))))')");
            migrationBuilder.Sql(@"EXEC(N'UPDATE n SET [AwardDocumentId] = (SELECT MAX(a.[DocumentId]) FROM [SupervisionTenderAwards] a
                JOIN [SupervisionDocuments] d ON d.[Id] = a.[DocumentId] WHERE d.[TenderId] = n.[TenderId] AND d.[Status] = 3 AND d.[Id] < n.[Id])
                FROM [SupervisionDocuments] n WHERE n.[Kind] = 64')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionSettings_Days",
                table: "SupervisionSettings",
                sql: "[WarrantyMonths] >= 0 AND [StaleProjectDays] > 0 AND [VisitEntryDays] > 0 AND [ContractorStartDays] > 0 AND [GuaranteeFirstAlertDays] > [GuaranteeSecondAlertDays] AND [GuaranteeSecondAlertDays] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionDocuments_AwardDocumentId",
                table: "SupervisionDocuments",
                column: "AwardDocumentId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionDocuments_Owner",
                table: "SupervisionDocuments",
                sql: "([Kind] IN (60, 61) OR [ProjectId] IS NOT NULL) AND ([Kind] NOT IN (62, 63, 64) OR [TenderId] IS NOT NULL) AND ([Kind] NOT IN (60, 61, 64) OR [ValidUntil] IS NOT NULL) AND ([Kind] = 64 OR [AwardDocumentId] IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionTenderSessionResults_BidId",
                table: "SupervisionTenderSessionResults",
                column: "BidId");

            migrationBuilder.AddForeignKey(
                name: "FK_SupervisionDocuments_SupervisionTenderAwards_AwardDocumentId",
                table: "SupervisionDocuments",
                column: "AwardDocumentId",
                principalTable: "SupervisionTenderAwards",
                principalColumn: "DocumentId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SupervisionDocuments_SupervisionTenderAwards_AwardDocumentId",
                table: "SupervisionDocuments");

            migrationBuilder.DropTable(
                name: "SupervisionTenderSessionResults");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionSettings_Days",
                table: "SupervisionSettings");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionDocuments_AwardDocumentId",
                table: "SupervisionDocuments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionDocuments_Owner",
                table: "SupervisionDocuments");

            migrationBuilder.DropColumn(
                name: "InquiryContact",
                table: "SupervisionTenders");

            migrationBuilder.DropColumn(
                name: "ReadyAt",
                table: "SupervisionTenders");

            migrationBuilder.DropColumn(
                name: "Scope",
                table: "SupervisionTenders");

            migrationBuilder.DropColumn(
                name: "SigningAlertAt",
                table: "SupervisionTenders");

            migrationBuilder.DropColumn(
                name: "ContractorStartDays",
                table: "SupervisionSettings");

            migrationBuilder.DropColumn(
                name: "AwardDocumentId",
                table: "SupervisionDocuments");

            migrationBuilder.DropColumn(
                name: "StepAlertAt",
                table: "SupervisionContracts");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionSettings_Days",
                table: "SupervisionSettings",
                sql: "[WarrantyMonths] >= 0 AND [StaleProjectDays] > 0 AND [VisitEntryDays] > 0 AND [GuaranteeFirstAlertDays] > [GuaranteeSecondAlertDays] AND [GuaranteeSecondAlertDays] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionDocuments_Owner",
                table: "SupervisionDocuments",
                sql: "([Kind] IN (60, 61) OR [ProjectId] IS NOT NULL) AND ([Kind] NOT IN (62, 63, 64) OR [TenderId] IS NOT NULL) AND ([Kind] NOT IN (60, 61, 64) OR [ValidUntil] IS NOT NULL)");
        }
    }
}
