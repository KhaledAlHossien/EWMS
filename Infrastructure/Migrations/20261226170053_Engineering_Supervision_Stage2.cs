using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// فرع الإشراف الهندسي — المرحلة 2: وثائق الموقع والزيارات وملاحظاتها وحصر الكميات ومطابقة المواد (12 جدولاً)، ومرفقات الوثائق
    /// </summary>
    public partial class Engineering_Supervision_Stage2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionAttachments_OneOwner",
                table: "SupervisionAttachments");

            migrationBuilder.AddColumn<int>(
                name: "DocumentId",
                table: "SupervisionAttachments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FindingId",
                table: "SupervisionAttachments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SupervisionDocuments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    ContractId = table.Column<int>(type: "int", nullable: true),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Source = table.Column<int>(type: "int", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PaperNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DocumentDate = table.Column<DateTime>(type: "date", nullable: false),
                    EffectiveDate = table.Column<DateTime>(type: "date", nullable: true),
                    SiteHandoverDate = table.Column<DateTime>(type: "date", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StatusReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Summary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionDocuments", x => x.Id);
                    table.CheckConstraint("CK_SupervisionDocuments_Cancelled", "[Status] <> 5 OR [StatusReason] IS NOT NULL");
                    table.CheckConstraint("CK_SupervisionDocuments_Contract", "[Kind] IN (1, 2, 9, 10, 11, 12) OR [ContractId] IS NOT NULL");
                    table.CheckConstraint("CK_SupervisionDocuments_Effective", "[Status] <> 3 OR [Kind] NOT IN (3, 8) OR [EffectiveDate] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_SupervisionDocuments_SupervisionContracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "SupervisionContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionDocuments_SupervisionProjects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "SupervisionProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionDocuments_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionNumberSequences",
                columns: table => new
                {
                    DocumentKind = table.Column<int>(type: "int", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    LastNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionNumberSequences", x => new { x.DocumentKind, x.Year });
                });

            migrationBuilder.CreateTable(
                name: "SupervisionApprovals",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    PersonName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionApprovals", x => x.Id);
                    table.CheckConstraint("CK_SupervisionApprovals_OnePerson", "(CASE WHEN [UserId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [PersonName] IS NULL THEN 0 ELSE 1 END) = 1");
                    table.ForeignKey(
                        name: "FK_SupervisionApprovals_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionApprovals_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionCommitteeMembers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    PersonName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Role = table.Column<int>(type: "int", nullable: false),
                    JobTitle = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionCommitteeMembers", x => x.Id);
                    table.CheckConstraint("CK_SupervisionCommitteeMembers_OnePerson", "(CASE WHEN [UserId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [PersonName] IS NULL THEN 0 ELSE 1 END) = 1");
                    table.ForeignKey(
                        name: "FK_SupervisionCommitteeMembers_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionCommitteeMembers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionFindings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ContractId = table.Column<int>(type: "int", nullable: false),
                    RefNumber = table.Column<int>(type: "int", nullable: false),
                    OpenedInDocumentId = table.Column<int>(type: "int", nullable: false),
                    ContractItemId = table.Column<int>(type: "int", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    CorrectiveAction = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ResponsibleParty = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FirstDueDate = table.Column<DateTime>(type: "date", nullable: true),
                    DueDate = table.Column<DateTime>(type: "date", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ClosedInDocumentId = table.Column<int>(type: "int", nullable: true),
                    OverdueNotifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionFindings", x => x.Id);
                    table.CheckConstraint("CK_SupervisionFindings_Closed", "[Status] <> 2 OR [ClosedInDocumentId] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_SupervisionFindings_SupervisionContractItems_ContractItemId",
                        column: x => x.ContractItemId,
                        principalTable: "SupervisionContractItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionFindings_SupervisionContracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "SupervisionContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionFindings_SupervisionDocuments_ClosedInDocumentId",
                        column: x => x.ClosedInDocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionFindings_SupervisionDocuments_OpenedInDocumentId",
                        column: x => x.OpenedInDocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionQuantityReports",
                columns: table => new
                {
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    StageNumber = table.Column<int>(type: "int", nullable: true),
                    IsFinal = table.Column<bool>(type: "bit", nullable: false),
                    IsCumulative = table.Column<bool>(type: "bit", nullable: false),
                    PeriodFrom = table.Column<DateTime>(type: "date", nullable: false),
                    PeriodTo = table.Column<DateTime>(type: "date", nullable: false),
                    ProgressPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    MeasuredPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    ExecutedValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionQuantityReports", x => x.DocumentId);
                    table.CheckConstraint("CK_SupervisionQuantityReports_Values", "[PeriodTo] >= [PeriodFrom] AND ([ProgressPercent] IS NULL OR [ProgressPercent] BETWEEN 0 AND 100) AND ([MeasuredPercent] IS NULL OR [MeasuredPercent] BETWEEN 0 AND 100)");
                    table.ForeignKey(
                        name: "FK_SupervisionQuantityReports_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionVisits",
                columns: table => new
                {
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    VisitType = table.Column<int>(type: "int", nullable: false),
                    PlannedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VisitedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EnteredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EnteredByUserId = table.Column<int>(type: "int", nullable: true),
                    ContractorRepresentative = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    SiteEngineer = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    WorksInProgress = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    WorkProgressPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    Recommendations = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ReferredTo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    NextVisitDate = table.Column<DateTime>(type: "date", nullable: true),
                    EntryReminderAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextVisitReminderAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionVisits", x => x.DocumentId);
                    table.CheckConstraint("CK_SupervisionVisits_Results", "([EnteredAt] IS NULL OR ([VisitedAt] IS NOT NULL AND [EnteredByUserId] IS NOT NULL)) AND ([WorkProgressPercent] IS NULL OR [WorkProgressPercent] BETWEEN 0 AND 100)");
                    table.ForeignKey(
                        name: "FK_SupervisionVisits_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionVisits_Users_EnteredByUserId",
                        column: x => x.EnteredByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionFindingFollowUps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FindingId = table.Column<int>(type: "int", nullable: false),
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    Treatment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Evidence = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Result = table.Column<int>(type: "int", nullable: false),
                    DueDate = table.Column<DateTime>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionFindingFollowUps", x => x.Id);
                    table.CheckConstraint("CK_SupervisionFindingFollowUps_Evidence", "[Result] <> 1 OR [Evidence] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_SupervisionFindingFollowUps_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionFindingFollowUps_SupervisionFindings_FindingId",
                        column: x => x.FindingId,
                        principalTable: "SupervisionFindings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionMaterialReports",
                columns: table => new
                {
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    WarehouseName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReceivedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReceivedDate = table.Column<DateTime>(type: "date", nullable: true),
                    WithdrawalReportNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    WithdrawalReportDate = table.Column<DateTime>(type: "date", nullable: true),
                    ControlReportNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ControlReportDate = table.Column<DateTime>(type: "date", nullable: true),
                    QuantityReportId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionMaterialReports", x => x.DocumentId);
                    table.ForeignKey(
                        name: "FK_SupervisionMaterialReports_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionMaterialReports_SupervisionQuantityReports_QuantityReportId",
                        column: x => x.QuantityReportId,
                        principalTable: "SupervisionQuantityReports",
                        principalColumn: "DocumentId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionQuantityLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReportId = table.Column<int>(type: "int", nullable: false),
                    ContractItemId = table.Column<int>(type: "int", nullable: false),
                    ExecutionQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    SupervisionQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    ContractorQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionQuantityLines", x => x.Id);
                    table.CheckConstraint("CK_SupervisionQuantityLines_Values", "([ExecutionQuantity] IS NOT NULL OR [SupervisionQuantity] IS NOT NULL OR [ContractorQuantity] IS NOT NULL) AND ([ExecutionQuantity] IS NULL OR [ExecutionQuantity] >= 0) AND ([SupervisionQuantity] IS NULL OR [SupervisionQuantity] >= 0) AND ([ContractorQuantity] IS NULL OR [ContractorQuantity] >= 0)");
                    table.ForeignKey(
                        name: "FK_SupervisionQuantityLines_SupervisionContractItems_ContractItemId",
                        column: x => x.ContractItemId,
                        principalTable: "SupervisionContractItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionQuantityLines_SupervisionQuantityReports_ReportId",
                        column: x => x.ReportId,
                        principalTable: "SupervisionQuantityReports",
                        principalColumn: "DocumentId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionVisitChecks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    ContractItemId = table.Column<int>(type: "int", nullable: true),
                    Subject = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Result = table.Column<int>(type: "int", nullable: false),
                    FindingId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionVisitChecks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupervisionVisitChecks_SupervisionContractItems_ContractItemId",
                        column: x => x.ContractItemId,
                        principalTable: "SupervisionContractItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionVisitChecks_SupervisionFindings_FindingId",
                        column: x => x.FindingId,
                        principalTable: "SupervisionFindings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionVisitChecks_SupervisionVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "SupervisionVisits",
                        principalColumn: "DocumentId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionMaterialLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReportId = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    MaterialCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Material = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    WithdrawnQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    ExecutedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    ReturnedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    ProposedAction = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionMaterialLines", x => x.Id);
                    table.CheckConstraint("CK_SupervisionMaterialLines_Values", "[WithdrawnQuantity] >= 0 AND [ExecutedQuantity] >= 0 AND [ReturnedQuantity] >= 0 AND ([UnitPrice] IS NULL OR [UnitPrice] >= 0)");
                    table.ForeignKey(
                        name: "FK_SupervisionMaterialLines_SupervisionMaterialReports_ReportId",
                        column: x => x.ReportId,
                        principalTable: "SupervisionMaterialReports",
                        principalColumn: "DocumentId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionAttachments_DocumentId",
                table: "SupervisionAttachments",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionAttachments_FindingId",
                table: "SupervisionAttachments",
                column: "FindingId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionAttachments_Finding",
                table: "SupervisionAttachments",
                sql: "[FindingId] IS NULL OR [DocumentId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionAttachments_OneOwner",
                table: "SupervisionAttachments",
                sql: "(CASE WHEN [ProjectId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ContractId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ContractorId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [GuaranteeId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [DocumentId] IS NULL THEN 0 ELSE 1 END) = 1");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionApprovals_DocumentId",
                table: "SupervisionApprovals",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionApprovals_UserId",
                table: "SupervisionApprovals",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionCommitteeMembers_DocumentId",
                table: "SupervisionCommitteeMembers",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionCommitteeMembers_UserId",
                table: "SupervisionCommitteeMembers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionDocuments_ContractId_Kind_DocumentDate",
                table: "SupervisionDocuments",
                columns: new[] { "ContractId", "Kind", "DocumentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionDocuments_CreatedByUserId",
                table: "SupervisionDocuments",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionDocuments_Milestone",
                table: "SupervisionDocuments",
                columns: new[] { "ContractId", "Kind" },
                unique: true,
                filter: "[Status] = 3 AND [Kind] IN (3, 8)");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionDocuments_Number",
                table: "SupervisionDocuments",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionDocuments_ProjectId_Kind_DocumentDate",
                table: "SupervisionDocuments",
                columns: new[] { "ProjectId", "Kind", "DocumentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionFindingFollowUps_DocumentId",
                table: "SupervisionFindingFollowUps",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionFindingFollowUps_FindingId_DocumentId",
                table: "SupervisionFindingFollowUps",
                columns: new[] { "FindingId", "DocumentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionFindings_ClosedInDocumentId",
                table: "SupervisionFindings",
                column: "ClosedInDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionFindings_ContractId_RefNumber",
                table: "SupervisionFindings",
                columns: new[] { "ContractId", "RefNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionFindings_ContractId_Status_DueDate",
                table: "SupervisionFindings",
                columns: new[] { "ContractId", "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionFindings_ContractItemId",
                table: "SupervisionFindings",
                column: "ContractItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionFindings_DueDate",
                table: "SupervisionFindings",
                column: "DueDate",
                filter: "[Status] = 1 AND [DueDate] IS NOT NULL AND [OverdueNotifiedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionFindings_OpenedInDocumentId",
                table: "SupervisionFindings",
                column: "OpenedInDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionMaterialLines_ReportId_SortOrder",
                table: "SupervisionMaterialLines",
                columns: new[] { "ReportId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionMaterialReports_QuantityReportId",
                table: "SupervisionMaterialReports",
                column: "QuantityReportId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionQuantityLines_ContractItemId",
                table: "SupervisionQuantityLines",
                column: "ContractItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionQuantityLines_ReportId_ContractItemId",
                table: "SupervisionQuantityLines",
                columns: new[] { "ReportId", "ContractItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionVisitChecks_ContractItemId",
                table: "SupervisionVisitChecks",
                column: "ContractItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionVisitChecks_FindingId",
                table: "SupervisionVisitChecks",
                column: "FindingId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionVisitChecks_VisitId",
                table: "SupervisionVisitChecks",
                column: "VisitId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionVisits_EnteredByUserId",
                table: "SupervisionVisits",
                column: "EnteredByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionVisits_NextVisitDate",
                table: "SupervisionVisits",
                column: "NextVisitDate",
                filter: "[NextVisitDate] IS NOT NULL AND [NextVisitReminderAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionVisits_PlannedAt",
                table: "SupervisionVisits",
                column: "PlannedAt",
                filter: "[EnteredAt] IS NULL AND [EntryReminderAt] IS NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_SupervisionAttachments_SupervisionDocuments_DocumentId",
                table: "SupervisionAttachments",
                column: "DocumentId",
                principalTable: "SupervisionDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SupervisionAttachments_SupervisionFindings_FindingId",
                table: "SupervisionAttachments",
                column: "FindingId",
                principalTable: "SupervisionFindings",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // أوصاف صلاحيات المرحلة 1 التي زاد عليها ما أضافته هذه المرحلة (البذّار لا يحدّث الأوصاف)
            migrationBuilder.Sql(@"
UPDATE Permissions SET Description = N'حذف مشروع إشراف بلا عقود ولا جدول كميات ولا وثائق ولا مرفقات (مشاريع فرعه)' WHERE Name = N'DeleteSupervisionProject';
UPDATE Permissions SET Description = N'تعديل عقد قيد الإعداد وبنوده، ومرفقات العقود، واستلام تنبيهات مدة العقد ومباشرته وانتهائه حين لا متابع للمشروع (مشاريع فرعه)' WHERE Name = N'EditSupervisionContract';
UPDATE Permissions SET Description = N'حذف عقد قيد الإعداد بلا كفالات ولا وثائق ولا مرفقات (مشاريع فرعه)' WHERE Name = N'DeleteSupervisionContract';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // ما أدخلته المرحلة 2 في جداول غيرها: مرفقات الوثائق (ملفاتها يزيلها المنظّف)، وسجلها، وإشعاراتها، وصلاحياتها، وأثر
            // المباشرة والانتهاء على العقود
            migrationBuilder.Sql(@"
DELETE FROM SupervisionAttachments WHERE DocumentId IS NOT NULL;
DELETE FROM SupervisionActivityLogs WHERE EntityType = 9;
DELETE FROM Notifications WHERE Type BETWEEN 38 AND 44;
UPDATE SupervisionContracts SET Status = 3, CommencementDate = NULL, ActualEndDate = NULL WHERE Status IN (4, 5);
UPDATE SupervisionContracts SET TimeAlertPercent = NULL, QuantityAlertAt = NULL;
DELETE FROM Permissions WHERE Name IN (
    N'ViewSupervisionDocuments', N'CreateSupervisionDocument', N'EditSupervisionDocument', N'DeleteSupervisionDocument', N'ArchiveSupervisionDocument',
    N'ViewSupervisionVisits', N'CreateSupervisionVisit', N'EditSupervisionVisit', N'DeleteSupervisionVisit', N'EnterSupervisionVisitResults',
    N'ViewSupervisionQuantities', N'CreateSupervisionQuantityReport', N'EditSupervisionQuantityReport', N'DeleteSupervisionQuantityReport',
    N'ViewSupervisionMaterials', N'CreateSupervisionMaterialReport', N'EditSupervisionMaterialReport', N'DeleteSupervisionMaterialReport');
UPDATE Permissions SET Description = N'حذف مشروع إشراف بلا عقود ولا جدول كميات ولا مرفقات (مشاريع فرعه)' WHERE Name = N'DeleteSupervisionProject';
UPDATE Permissions SET Description = N'تعديل عقد قيد الإعداد وبنوده، ومرفقات العقود (مشاريع فرعه)' WHERE Name = N'EditSupervisionContract';
UPDATE Permissions SET Description = N'حذف عقد قيد الإعداد بلا كفالات ولا مرفقات (مشاريع فرعه)' WHERE Name = N'DeleteSupervisionContract';");

            migrationBuilder.DropForeignKey(
                name: "FK_SupervisionAttachments_SupervisionDocuments_DocumentId",
                table: "SupervisionAttachments");

            migrationBuilder.DropForeignKey(
                name: "FK_SupervisionAttachments_SupervisionFindings_FindingId",
                table: "SupervisionAttachments");

            migrationBuilder.DropTable(
                name: "SupervisionApprovals");

            migrationBuilder.DropTable(
                name: "SupervisionCommitteeMembers");

            migrationBuilder.DropTable(
                name: "SupervisionFindingFollowUps");

            migrationBuilder.DropTable(
                name: "SupervisionMaterialLines");

            migrationBuilder.DropTable(
                name: "SupervisionNumberSequences");

            migrationBuilder.DropTable(
                name: "SupervisionQuantityLines");

            migrationBuilder.DropTable(
                name: "SupervisionVisitChecks");

            migrationBuilder.DropTable(
                name: "SupervisionMaterialReports");

            migrationBuilder.DropTable(
                name: "SupervisionFindings");

            migrationBuilder.DropTable(
                name: "SupervisionVisits");

            migrationBuilder.DropTable(
                name: "SupervisionQuantityReports");

            migrationBuilder.DropTable(
                name: "SupervisionDocuments");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionAttachments_DocumentId",
                table: "SupervisionAttachments");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionAttachments_FindingId",
                table: "SupervisionAttachments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionAttachments_Finding",
                table: "SupervisionAttachments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionAttachments_OneOwner",
                table: "SupervisionAttachments");

            migrationBuilder.DropColumn(
                name: "DocumentId",
                table: "SupervisionAttachments");

            migrationBuilder.DropColumn(
                name: "FindingId",
                table: "SupervisionAttachments");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionAttachments_OneOwner",
                table: "SupervisionAttachments",
                sql: "(CASE WHEN [ProjectId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ContractId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ContractorId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [GuaranteeId] IS NULL THEN 0 ELSE 1 END) = 1");
        }
    }
}
