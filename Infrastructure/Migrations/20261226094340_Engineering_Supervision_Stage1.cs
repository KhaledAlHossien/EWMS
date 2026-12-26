using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Engineering_Supervision_Stage1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SupervisionContractors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CompanyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    NationalId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Specialty = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CommercialRegister = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CommercialRegisterExpiry = table.Column<DateTime>(type: "date", nullable: true),
                    UnionMembership = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UnionMembershipExpiry = table.Column<DateTime>(type: "date", nullable: true),
                    FinancialCapacityUsd = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StatusReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StatusDecisionNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    StatusDecisionDate = table.Column<DateTime>(type: "date", nullable: true),
                    StatusUntil = table.Column<DateTime>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionContractors", x => x.Id);
                    table.CheckConstraint("CK_SupervisionContractors_Status", "[Status] = 1 OR [StatusReason] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_SupervisionContractors_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionExecutingBranches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionExecutingBranches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupervisionExecutingBranches_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionSettings",
                columns: table => new
                {
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    DailyPenaltyPercent = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: false),
                    PenaltyDoublesEveryDays = table.Column<int>(type: "int", nullable: true),
                    PenaltyCapPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    MaxDelayDays = table.Column<int>(type: "int", nullable: true),
                    FinalGuaranteePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    RetentionPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    ChangeLimitPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    WarrantyMonths = table.Column<int>(type: "int", nullable: false),
                    StaleProjectDays = table.Column<int>(type: "int", nullable: false),
                    VisitEntryDays = table.Column<int>(type: "int", nullable: false),
                    GuaranteeFirstAlertDays = table.Column<int>(type: "int", nullable: false),
                    GuaranteeSecondAlertDays = table.Column<int>(type: "int", nullable: false),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionSettings", x => x.BranchId);
                    table.CheckConstraint("CK_SupervisionSettings_Days", "[WarrantyMonths] >= 0 AND [StaleProjectDays] > 0 AND [VisitEntryDays] > 0 AND [GuaranteeFirstAlertDays] > [GuaranteeSecondAlertDays] AND [GuaranteeSecondAlertDays] >= 0");
                    table.CheckConstraint("CK_SupervisionSettings_Percents", "[DailyPenaltyPercent] BETWEEN 0 AND 100 AND [PenaltyCapPercent] BETWEEN 0 AND 100 AND [FinalGuaranteePercent] BETWEEN 0 AND 100 AND [RetentionPercent] BETWEEN 0 AND 100 AND [ChangeLimitPercent] BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_SupervisionSettings_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionSettings_Users_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionProjects",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    StudyProjectId = table.Column<int>(type: "int", nullable: true),
                    StudyVersion = table.Column<int>(type: "int", nullable: true),
                    ExecutingBranchId = table.Column<int>(type: "int", nullable: false),
                    SiteId = table.Column<int>(type: "int", nullable: true),
                    FollowerUserId = table.Column<int>(type: "int", nullable: true),
                    Code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OwnerBeneficiaryId = table.Column<int>(type: "int", nullable: true),
                    OwnerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SubBeneficiaryId = table.Column<int>(type: "int", nullable: true),
                    SubOwnerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    GovernorateCode = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    Area = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    WorkType = table.Column<int>(type: "int", nullable: false),
                    ExecutionOrderNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ExecutionOrderDate = table.Column<DateTime>(type: "date", nullable: false),
                    OwnerContractNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    OwnerContractDate = table.Column<DateTime>(type: "date", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StaleNotifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionProjects", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupervisionProjects_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionProjects_Sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "Sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionProjects_StudyBeneficiaries_OwnerBeneficiaryId",
                        column: x => x.OwnerBeneficiaryId,
                        principalTable: "StudyBeneficiaries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionProjects_StudyProjects_StudyProjectId",
                        column: x => x.StudyProjectId,
                        principalTable: "StudyProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionProjects_StudySubBeneficiaries_SubBeneficiaryId",
                        column: x => x.SubBeneficiaryId,
                        principalTable: "StudySubBeneficiaries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionProjects_SupervisionExecutingBranches_ExecutingBranchId",
                        column: x => x.ExecutingBranchId,
                        principalTable: "SupervisionExecutingBranches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionProjects_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionProjects_Users_FollowerUserId",
                        column: x => x.FollowerUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionActivityLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BranchId = table.Column<int>(type: "int", nullable: true),
                    ProjectId = table.Column<int>(type: "int", nullable: true),
                    EntityType = table.Column<int>(type: "int", nullable: false),
                    EntityId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionActivityLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupervisionActivityLogs_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionActivityLogs_SupervisionProjects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "SupervisionProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionActivityLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionBoqs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    Currency = table.Column<int>(type: "int", nullable: false),
                    SourceFileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    ImportedByUserId = table.Column<int>(type: "int", nullable: false),
                    ImportedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionBoqs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupervisionBoqs_SupervisionProjects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "SupervisionProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionBoqs_Users_ImportedByUserId",
                        column: x => x.ImportedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionContracts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    ContractorId = table.Column<int>(type: "int", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Scope = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Currency = table.Column<int>(type: "int", nullable: false),
                    UsdToSypRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    Value = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ContractDate = table.Column<DateTime>(type: "date", nullable: true),
                    CertifiedDate = table.Column<DateTime>(type: "date", nullable: true),
                    DurationDays = table.Column<int>(type: "int", nullable: false),
                    CommencementDate = table.Column<DateTime>(type: "date", nullable: true),
                    ActualEndDate = table.Column<DateTime>(type: "date", nullable: true),
                    WarrantyStart = table.Column<DateTime>(type: "date", nullable: true),
                    WarrantyEnd = table.Column<DateTime>(type: "date", nullable: true),
                    DailyPenaltyPercent = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: false),
                    PenaltyDoublesEveryDays = table.Column<int>(type: "int", nullable: true),
                    PenaltyCapPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    MaxDelayDays = table.Column<int>(type: "int", nullable: true),
                    FinalGuaranteePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    RetentionPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    ChangeLimitPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    WarrantyMonths = table.Column<int>(type: "int", nullable: false),
                    PaymentTerms = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TimeAlertPercent = table.Column<int>(type: "int", nullable: true),
                    QuantityAlertAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    WarrantyAlertAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosingReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionContracts", x => x.Id);
                    table.CheckConstraint("CK_SupervisionContracts_Closing", "[Status] NOT IN (8, 9) OR [ClosingReason] IS NOT NULL");
                    table.CheckConstraint("CK_SupervisionContracts_Percents", "[DailyPenaltyPercent] BETWEEN 0 AND 100 AND [PenaltyCapPercent] BETWEEN 0 AND 100 AND [FinalGuaranteePercent] BETWEEN 0 AND 100 AND [RetentionPercent] BETWEEN 0 AND 100 AND [ChangeLimitPercent] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_SupervisionContracts_Values", "[Value] >= 0 AND [DurationDays] > 0 AND [WarrantyMonths] >= 0 AND ([UsdToSypRate] IS NULL OR [UsdToSypRate] > 0)");
                    table.ForeignKey(
                        name: "FK_SupervisionContracts_SupervisionContractors_ContractorId",
                        column: x => x.ContractorId,
                        principalTable: "SupervisionContractors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionContracts_SupervisionProjects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "SupervisionProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionContracts_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionBoqItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BoqId = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Section = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    EstimatedUnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionBoqItems", x => x.Id);
                    table.CheckConstraint("CK_SupervisionBoqItems_Values", "[Quantity] >= 0 AND ([EstimatedUnitPrice] IS NULL OR [EstimatedUnitPrice] >= 0)");
                    table.ForeignKey(
                        name: "FK_SupervisionBoqItems_SupervisionBoqs_BoqId",
                        column: x => x.BoqId,
                        principalTable: "SupervisionBoqs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionGuarantees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ContractId = table.Column<int>(type: "int", nullable: true),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Form = table.Column<int>(type: "int", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BankName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<int>(type: "int", nullable: false),
                    IssueDate = table.Column<DateTime>(type: "date", nullable: false),
                    ExpiryDate = table.Column<DateTime>(type: "date", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    DecisionDate = table.Column<DateTime>(type: "date", nullable: true),
                    DecisionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DecidedByUserId = table.Column<int>(type: "int", nullable: true),
                    FirstAlertAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SecondAlertAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionGuarantees", x => x.Id);
                    table.CheckConstraint("CK_SupervisionGuarantees_Amount", "[Amount] >= 0");
                    table.CheckConstraint("CK_SupervisionGuarantees_Decision", "[Status] = 1 OR [DecisionDate] IS NOT NULL");
                    table.CheckConstraint("CK_SupervisionGuarantees_OneOwner", "(CASE WHEN [ContractId] IS NULL THEN 0 ELSE 1 END) = 1");
                    table.ForeignKey(
                        name: "FK_SupervisionGuarantees_SupervisionContracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "SupervisionContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionGuarantees_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionGuarantees_Users_DecidedByUserId",
                        column: x => x.DecidedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionContractItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ContractId = table.Column<int>(type: "int", nullable: false),
                    BoqItemId = table.Column<int>(type: "int", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionContractItems", x => x.Id);
                    table.CheckConstraint("CK_SupervisionContractItems_Values", "[Quantity] >= 0 AND [UnitPrice] >= 0");
                    table.ForeignKey(
                        name: "FK_SupervisionContractItems_SupervisionBoqItems_BoqItemId",
                        column: x => x.BoqItemId,
                        principalTable: "SupervisionBoqItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionContractItems_SupervisionContracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "SupervisionContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionAttachments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<int>(type: "int", nullable: true),
                    ContractId = table.Column<int>(type: "int", nullable: true),
                    ContractorId = table.Column<int>(type: "int", nullable: true),
                    GuaranteeId = table.Column<int>(type: "int", nullable: true),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Caption = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Size = table.Column<long>(type: "bigint", nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    UploadedByUserId = table.Column<int>(type: "int", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionAttachments", x => x.Id);
                    table.CheckConstraint("CK_SupervisionAttachments_OneOwner", "(CASE WHEN [ProjectId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ContractId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ContractorId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [GuaranteeId] IS NULL THEN 0 ELSE 1 END) = 1");
                    table.ForeignKey(
                        name: "FK_SupervisionAttachments_SupervisionContractors_ContractorId",
                        column: x => x.ContractorId,
                        principalTable: "SupervisionContractors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionAttachments_SupervisionContracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "SupervisionContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionAttachments_SupervisionGuarantees_GuaranteeId",
                        column: x => x.GuaranteeId,
                        principalTable: "SupervisionGuarantees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionAttachments_SupervisionProjects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "SupervisionProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionAttachments_Users_UploadedByUserId",
                        column: x => x.UploadedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionActivityLogs_BranchId",
                table: "SupervisionActivityLogs",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionActivityLogs_EntityType_EntityId",
                table: "SupervisionActivityLogs",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionActivityLogs_ProjectId_CreatedAt",
                table: "SupervisionActivityLogs",
                columns: new[] { "ProjectId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionActivityLogs_UserId",
                table: "SupervisionActivityLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionAttachments_ContractId",
                table: "SupervisionAttachments",
                column: "ContractId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionAttachments_ContractorId",
                table: "SupervisionAttachments",
                column: "ContractorId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionAttachments_GuaranteeId",
                table: "SupervisionAttachments",
                column: "GuaranteeId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionAttachments_ProjectId",
                table: "SupervisionAttachments",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionAttachments_StorageKey",
                table: "SupervisionAttachments",
                column: "StorageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionAttachments_UploadedByUserId",
                table: "SupervisionAttachments",
                column: "UploadedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionBoqItems_BoqId_Code",
                table: "SupervisionBoqItems",
                columns: new[] { "BoqId", "Code" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionBoqItems_BoqId_SortOrder",
                table: "SupervisionBoqItems",
                columns: new[] { "BoqId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionBoqs_Current",
                table: "SupervisionBoqs",
                column: "ProjectId",
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionBoqs_ImportedByUserId",
                table: "SupervisionBoqs",
                column: "ImportedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionBoqs_ProjectId_VersionNumber",
                table: "SupervisionBoqs",
                columns: new[] { "ProjectId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContractItems_BoqItemId",
                table: "SupervisionContractItems",
                column: "BoqItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContractItems_ContractId_BoqItemId",
                table: "SupervisionContractItems",
                columns: new[] { "ContractId", "BoqItemId" },
                unique: true,
                filter: "[BoqItemId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContractItems_ContractId_SortOrder",
                table: "SupervisionContractItems",
                columns: new[] { "ContractId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContractors_CommercialRegister",
                table: "SupervisionContractors",
                column: "CommercialRegister",
                unique: true,
                filter: "[CommercialRegister] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContractors_CreatedByUserId",
                table: "SupervisionContractors",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContractors_Name",
                table: "SupervisionContractors",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContractors_NationalId",
                table: "SupervisionContractors",
                column: "NationalId",
                unique: true,
                filter: "[NationalId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContracts_ContractorId",
                table: "SupervisionContracts",
                column: "ContractorId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContracts_CreatedByUserId",
                table: "SupervisionContracts",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContracts_Number",
                table: "SupervisionContracts",
                column: "Number",
                unique: true,
                filter: "[Number] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContracts_ProjectId_Status",
                table: "SupervisionContracts",
                columns: new[] { "ProjectId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionExecutingBranches_BranchId_Name",
                table: "SupervisionExecutingBranches",
                columns: new[] { "BranchId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionGuarantees_ContractId",
                table: "SupervisionGuarantees",
                column: "ContractId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionGuarantees_CreatedByUserId",
                table: "SupervisionGuarantees",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionGuarantees_DecidedByUserId",
                table: "SupervisionGuarantees",
                column: "DecidedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionGuarantees_Status_ExpiryDate",
                table: "SupervisionGuarantees",
                columns: new[] { "Status", "ExpiryDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionProjects_BranchId_Code",
                table: "SupervisionProjects",
                columns: new[] { "BranchId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionProjects_BranchId_SiteId",
                table: "SupervisionProjects",
                columns: new[] { "BranchId", "SiteId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionProjects_BranchId_Status_CreatedAt",
                table: "SupervisionProjects",
                columns: new[] { "BranchId", "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionProjects_CreatedByUserId",
                table: "SupervisionProjects",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionProjects_ExecutingBranchId",
                table: "SupervisionProjects",
                column: "ExecutingBranchId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionProjects_FollowerUserId",
                table: "SupervisionProjects",
                column: "FollowerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionProjects_OwnerBeneficiaryId",
                table: "SupervisionProjects",
                column: "OwnerBeneficiaryId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionProjects_SiteId",
                table: "SupervisionProjects",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionProjects_StudyProjectId",
                table: "SupervisionProjects",
                column: "StudyProjectId",
                unique: true,
                filter: "[StudyProjectId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionProjects_SubBeneficiaryId",
                table: "SupervisionProjects",
                column: "SubBeneficiaryId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionSettings_UpdatedByUserId",
                table: "SupervisionSettings",
                column: "UpdatedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SupervisionActivityLogs");

            migrationBuilder.DropTable(
                name: "SupervisionAttachments");

            migrationBuilder.DropTable(
                name: "SupervisionContractItems");

            migrationBuilder.DropTable(
                name: "SupervisionSettings");

            migrationBuilder.DropTable(
                name: "SupervisionGuarantees");

            migrationBuilder.DropTable(
                name: "SupervisionBoqItems");

            migrationBuilder.DropTable(
                name: "SupervisionContracts");

            migrationBuilder.DropTable(
                name: "SupervisionBoqs");

            migrationBuilder.DropTable(
                name: "SupervisionContractors");

            migrationBuilder.DropTable(
                name: "SupervisionProjects");

            migrationBuilder.DropTable(
                name: "SupervisionExecutingBranches");
        }
    }
}
