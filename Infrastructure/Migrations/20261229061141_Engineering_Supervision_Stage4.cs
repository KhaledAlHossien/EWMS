using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure.Migrations
{
    /// <summary>
    /// فرع الإشراف الهندسي — المرحلة 4: التعاقد. عمليات التعاقد وبنودها ومعاييرها، والعروض وعلاماتها وأسعارها، ومحاضر الجلسات والترسية،
    /// والتظلمات، وبطاقتا التحقق (11 جدولاً)، وفرع الوثيقة (قرار لجنة الفض بلا مشروع)
    /// </summary>
    public partial class Engineering_Supervision_Stage4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionGuarantees_OneOwner",
                table: "SupervisionGuarantees");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionDocuments_Contract",
                table: "SupervisionDocuments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionAttachments_OneOwner",
                table: "SupervisionAttachments");

            migrationBuilder.AddColumn<int>(
                name: "CommitteeValidityMonths",
                table: "SupervisionSettings",
                type: "int",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<decimal>(
                name: "DocsPassScore",
                table: "SupervisionSettings",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 60m);

            migrationBuilder.AddColumn<int>(
                name: "MinAnnouncementDays",
                table: "SupervisionSettings",
                type: "int",
                nullable: false,
                defaultValue: 15);

            migrationBuilder.AddColumn<int>(
                name: "ObjectionDays",
                table: "SupervisionSettings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "OfferValidityDays",
                table: "SupervisionSettings",
                type: "int",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<decimal>(
                name: "TechnicalPassScore",
                table: "SupervisionSettings",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 70m);

            migrationBuilder.AddColumn<decimal>(
                name: "TechnicalWeightPercent",
                table: "SupervisionSettings",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 60m);

            migrationBuilder.AddColumn<int>(
                name: "BidId",
                table: "SupervisionGuarantees",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ProjectId",
                table: "SupervisionDocuments",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "SupervisionDocuments",
                type: "int",
                nullable: true);

            // فرع الوثائق القائمة فرع مشروعها؛ ثم يصير إلزامياً
            migrationBuilder.Sql("UPDATE d SET BranchId = p.BranchId FROM SupervisionDocuments d JOIN SupervisionProjects p ON p.Id = d.ProjectId;");

            migrationBuilder.AlterColumn<int>(
                name: "BranchId",
                table: "SupervisionDocuments",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TenderId",
                table: "SupervisionDocuments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ValidUntil",
                table: "SupervisionDocuments",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TenderId",
                table: "SupervisionContracts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BidId",
                table: "SupervisionAttachments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TenderId",
                table: "SupervisionAttachments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SupervisionChecklistItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    List = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionChecklistItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionTenders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Path = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RequestingParty = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Justification = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    BudgetLine = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReservationNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ReservedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Currency = table.Column<int>(type: "int", nullable: false),
                    EstimatedValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    SecretValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    MaxDurationDays = table.Column<int>(type: "int", nullable: false),
                    InitialGuaranteeAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OfferValidityDays = table.Column<int>(type: "int", nullable: false),
                    DailyPenaltyPercent = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: false),
                    PenaltyDoublesEveryDays = table.Column<int>(type: "int", nullable: true),
                    PenaltyCapPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    MaxDelayDays = table.Column<int>(type: "int", nullable: true),
                    FinalGuaranteePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    RetentionPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    ChangeLimitPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    WarrantyMonths = table.Column<int>(type: "int", nullable: false),
                    PaymentTerms = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DocsPassScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    TechnicalPassScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    TechnicalWeightPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    AnnouncementNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    OpensAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosesAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReceivingPlace = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ShortPeriodReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ObjectionEndsOn = table.Column<DateTime>(type: "date", nullable: true),
                    AwardDeadline = table.Column<DateTime>(type: "date", nullable: true),
                    PreviousTenderId = table.Column<int>(type: "int", nullable: true),
                    Attempt = table.Column<int>(type: "int", nullable: false),
                    ClosingReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CommitteeAlertAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OpeningAlertAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeadlineAlertAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionTenders", x => x.Id);
                    table.CheckConstraint("CK_SupervisionTenders_Closing", "[Status] NOT IN (10, 11) OR [ClosingReason] IS NOT NULL");
                    table.CheckConstraint("CK_SupervisionTenders_Percents", "[DailyPenaltyPercent] BETWEEN 0 AND 100 AND [PenaltyCapPercent] BETWEEN 0 AND 100 AND [FinalGuaranteePercent] BETWEEN 0 AND 100 AND [RetentionPercent] BETWEEN 0 AND 100 AND [ChangeLimitPercent] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_SupervisionTenders_Period", "([Status] NOT BETWEEN 3 AND 9 OR ([OpensAt] IS NOT NULL AND [ClosesAt] IS NOT NULL)) AND ([ClosesAt] IS NULL OR [ClosesAt] > [OpensAt])");
                    table.CheckConstraint("CK_SupervisionTenders_Values", "[MaxDurationDays] > 0 AND [OfferValidityDays] >= 0 AND [WarrantyMonths] >= 0 AND [InitialGuaranteeAmount] >= 0 AND [DocsPassScore] >= 0 AND [Attempt] > 0 AND ([TechnicalPassScore] IS NULL OR [TechnicalPassScore] >= 0) AND ([TechnicalWeightPercent] IS NULL OR [TechnicalWeightPercent] BETWEEN 0 AND 100) AND ([ReservedAmount] IS NULL OR [ReservedAmount] >= 0) AND ([EstimatedValue] IS NULL OR [EstimatedValue] > 0) AND ([SecretValue] IS NULL OR [SecretValue] > 0)");
                    table.ForeignKey(
                        name: "FK_SupervisionTenders_SupervisionProjects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "SupervisionProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionTenders_SupervisionTenders_PreviousTenderId",
                        column: x => x.PreviousTenderId,
                        principalTable: "SupervisionTenders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionTenders_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionBids",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenderId = table.Column<int>(type: "int", nullable: false),
                    ContractorId = table.Column<int>(type: "int", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    ReceivedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DeliveredBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReceivedByUserId = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ExclusionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DocsScore = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: true),
                    TechnicalScore = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: true),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    DurationDays = table.Column<int>(type: "int", nullable: true),
                    OfferNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionBids", x => x.Id);
                    table.CheckConstraint("CK_SupervisionBids_Outcome", "([Status] NOT IN (3, 5, 9) OR [ExclusionReason] IS NOT NULL) AND ([Status] <> 6 OR [Price] IS NOT NULL)");
                    table.CheckConstraint("CK_SupervisionBids_Values", "([Price] IS NULL OR [Price] > 0) AND ([DurationDays] IS NULL OR [DurationDays] > 0) AND ([DocsScore] IS NULL OR [DocsScore] >= 0) AND ([TechnicalScore] IS NULL OR [TechnicalScore] >= 0) AND [Sequence] > 0");
                    table.ForeignKey(
                        name: "FK_SupervisionBids_SupervisionContractors_ContractorId",
                        column: x => x.ContractorId,
                        principalTable: "SupervisionContractors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionBids_SupervisionTenders_TenderId",
                        column: x => x.TenderId,
                        principalTable: "SupervisionTenders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionBids_Users_ReceivedByUserId",
                        column: x => x.ReceivedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionComplaints",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenderId = table.Column<int>(type: "int", nullable: false),
                    ContractorId = table.Column<int>(type: "int", nullable: false),
                    FiledAt = table.Column<DateTime>(type: "date", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Decision = table.Column<int>(type: "int", nullable: false),
                    DecisionNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DecidedAt = table.Column<DateTime>(type: "date", nullable: true),
                    DecidedByUserId = table.Column<int>(type: "int", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionComplaints", x => x.Id);
                    table.CheckConstraint("CK_SupervisionComplaints_Decision", "[Decision] = 1 OR ([DecisionNote] IS NOT NULL AND [DecidedAt] IS NOT NULL AND [DecidedByUserId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_SupervisionComplaints_SupervisionContractors_ContractorId",
                        column: x => x.ContractorId,
                        principalTable: "SupervisionContractors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionComplaints_SupervisionTenders_TenderId",
                        column: x => x.TenderId,
                        principalTable: "SupervisionTenders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionComplaints_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionComplaints_Users_DecidedByUserId",
                        column: x => x.DecidedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionTenderCriteria",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenderId = table.Column<int>(type: "int", nullable: false),
                    Phase = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MaxScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IsMandatory = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionTenderCriteria", x => x.Id);
                    table.CheckConstraint("CK_SupervisionTenderCriteria_Values", "[MaxScore] > 0 AND [Phase] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_SupervisionTenderCriteria_SupervisionTenders_TenderId",
                        column: x => x.TenderId,
                        principalTable: "SupervisionTenders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionTenderItems",
                columns: table => new
                {
                    TenderId = table.Column<int>(type: "int", nullable: false),
                    BoqItemId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionTenderItems", x => new { x.TenderId, x.BoqItemId });
                    table.CheckConstraint("CK_SupervisionTenderItems_Quantity", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_SupervisionTenderItems_SupervisionBoqItems_BoqItemId",
                        column: x => x.BoqItemId,
                        principalTable: "SupervisionBoqItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionTenderItems_SupervisionTenders_TenderId",
                        column: x => x.TenderId,
                        principalTable: "SupervisionTenders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionBidPrices",
                columns: table => new
                {
                    BidId = table.Column<int>(type: "int", nullable: false),
                    BoqItemId = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionBidPrices", x => new { x.BidId, x.BoqItemId });
                    table.CheckConstraint("CK_SupervisionBidPrices_Price", "[UnitPrice] >= 0");
                    table.ForeignKey(
                        name: "FK_SupervisionBidPrices_SupervisionBids_BidId",
                        column: x => x.BidId,
                        principalTable: "SupervisionBids",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionBidPrices_SupervisionBoqItems_BoqItemId",
                        column: x => x.BoqItemId,
                        principalTable: "SupervisionBoqItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionChecklistAnswers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    BidId = table.Column<int>(type: "int", nullable: true),
                    ContractId = table.Column<int>(type: "int", nullable: true),
                    IsAvailable = table.Column<bool>(type: "bit", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionChecklistAnswers", x => x.Id);
                    table.CheckConstraint("CK_SupervisionChecklistAnswers_OneOwner", "(CASE WHEN [BidId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ContractId] IS NULL THEN 0 ELSE 1 END) = 1");
                    table.ForeignKey(
                        name: "FK_SupervisionChecklistAnswers_SupervisionBids_BidId",
                        column: x => x.BidId,
                        principalTable: "SupervisionBids",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionChecklistAnswers_SupervisionChecklistItems_ItemId",
                        column: x => x.ItemId,
                        principalTable: "SupervisionChecklistItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionChecklistAnswers_SupervisionContracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "SupervisionContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionTenderSessions",
                columns: table => new
                {
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    Phase = table.Column<int>(type: "int", nullable: false),
                    CommitteeDocumentId = table.Column<int>(type: "int", nullable: false),
                    HeldAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Place = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ObserverName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CountMatches = table.Column<bool>(type: "bit", nullable: false),
                    NoBanned = table.Column<bool>(type: "bit", nullable: false),
                    NoKinship = table.Column<bool>(type: "bit", nullable: false),
                    RecommendedBidId = table.Column<int>(type: "int", nullable: true),
                    IsUnanimous = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionTenderSessions", x => x.DocumentId);
                    table.ForeignKey(
                        name: "FK_SupervisionTenderSessions_SupervisionBids_RecommendedBidId",
                        column: x => x.RecommendedBidId,
                        principalTable: "SupervisionBids",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionTenderSessions_SupervisionDocuments_CommitteeDocumentId",
                        column: x => x.CommitteeDocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionTenderSessions_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionBidScores",
                columns: table => new
                {
                    BidId = table.Column<int>(type: "int", nullable: false),
                    CriterionId = table.Column<int>(type: "int", nullable: false),
                    Score = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionBidScores", x => new { x.BidId, x.CriterionId });
                    table.CheckConstraint("CK_SupervisionBidScores_Score", "[Score] >= 0");
                    table.ForeignKey(
                        name: "FK_SupervisionBidScores_SupervisionBids_BidId",
                        column: x => x.BidId,
                        principalTable: "SupervisionBids",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionBidScores_SupervisionTenderCriteria_CriterionId",
                        column: x => x.CriterionId,
                        principalTable: "SupervisionTenderCriteria",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupervisionTenderAwards",
                columns: table => new
                {
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    SessionDocumentId = table.Column<int>(type: "int", nullable: false),
                    BidId = table.Column<int>(type: "int", nullable: false),
                    ReserveBidId = table.Column<int>(type: "int", nullable: true),
                    Value = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DurationDays = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupervisionTenderAwards", x => x.DocumentId);
                    table.CheckConstraint("CK_SupervisionTenderAwards_Values", "[Value] > 0 AND [DurationDays] > 0 AND ([ReserveBidId] IS NULL OR [ReserveBidId] <> [BidId])");
                    table.ForeignKey(
                        name: "FK_SupervisionTenderAwards_SupervisionBids_BidId",
                        column: x => x.BidId,
                        principalTable: "SupervisionBids",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionTenderAwards_SupervisionBids_ReserveBidId",
                        column: x => x.ReserveBidId,
                        principalTable: "SupervisionBids",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupervisionTenderAwards_SupervisionDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "SupervisionDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupervisionTenderAwards_SupervisionTenderSessions_SessionDocumentId",
                        column: x => x.SessionDocumentId,
                        principalTable: "SupervisionTenderSessions",
                        principalColumn: "DocumentId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "SupervisionChecklistItems",
                columns: new[] { "Id", "IsActive", "List", "SortOrder", "Text" },
                values: new object[,]
                {
                    { 1, true, 1, 1, "صورة لا حكم عليه لم تتجاوز 3 أشهر" },
                    { 2, true, 1, 2, "صورة هوية" },
                    { 3, true, 1, 3, "سجل تجاري أو صناعي" },
                    { 4, true, 1, 4, "عضوية مقاولين" },
                    { 5, true, 1, 5, "ملاءة مالية متناسبة مع المشروع" },
                    { 6, true, 1, 6, "تقييم سابق للمقاول" },
                    { 7, true, 1, 7, "عمل سابق مع إدارة الإنشاءات" },
                    { 8, true, 1, 8, "عمل سابق مشابه (تُحدد الجهة)" },
                    { 9, true, 1, 9, "كادر فني هندسي" },
                    { 10, true, 2, 1, "أمر التنفيذ" },
                    { 11, true, 2, 2, "مخططات المشروع" },
                    { 12, true, 2, 3, "بنود الأعمال" },
                    { 13, true, 2, 4, "المواصفات الفنية" },
                    { 14, true, 2, 5, "دفتر الشروط" },
                    { 15, true, 2, 6, "بطاقة التحقق من متطلبات المقاول" },
                    { 16, true, 2, 7, "الشروط المالية والحقوقية" },
                    { 17, true, 2, 8, "التدقيق من الاستشاري" },
                    { 18, true, 2, 9, "محضر اعتماد المقاول" },
                    { 19, true, 2, 10, "البرنامج الزمني الأولي" }
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionSettings_Contracting",
                table: "SupervisionSettings",
                sql: "[MinAnnouncementDays] >= 0 AND [OfferValidityDays] >= 0 AND [ObjectionDays] >= 0 AND [CommitteeValidityMonths] > 0 AND [DocsPassScore] >= 0 AND [TechnicalPassScore] >= 0 AND [TechnicalWeightPercent] BETWEEN 0 AND 100");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionGuarantees_BidId",
                table: "SupervisionGuarantees",
                column: "BidId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionGuarantees_OneOwner",
                table: "SupervisionGuarantees",
                sql: "(CASE WHEN [ContractId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [BidId] IS NULL THEN 0 ELSE 1 END) = 1 AND ([BidId] IS NULL OR [Kind] = 1)");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionDocuments_BranchId_Kind_DocumentDate",
                table: "SupervisionDocuments",
                columns: new[] { "BranchId", "Kind", "DocumentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionDocuments_TenderId",
                table: "SupervisionDocuments",
                column: "TenderId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionDocuments_Contract",
                table: "SupervisionDocuments",
                sql: "[Kind] IN (1, 2, 9, 10, 11, 12, 60, 61, 62, 63, 64) OR [ContractId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionDocuments_Owner",
                table: "SupervisionDocuments",
                sql: "([Kind] IN (60, 61) OR [ProjectId] IS NOT NULL) AND ([Kind] NOT IN (62, 63, 64) OR [TenderId] IS NOT NULL) AND ([Kind] NOT IN (60, 61, 64) OR [ValidUntil] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionContracts_TenderId",
                table: "SupervisionContracts",
                column: "TenderId",
                unique: true,
                filter: "[TenderId] IS NOT NULL AND [Status] <> 9");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionAttachments_BidId",
                table: "SupervisionAttachments",
                column: "BidId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionAttachments_TenderId",
                table: "SupervisionAttachments",
                column: "TenderId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionAttachments_OneOwner",
                table: "SupervisionAttachments",
                sql: "(CASE WHEN [ProjectId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ContractId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ContractorId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [GuaranteeId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [DocumentId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [TenderId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [BidId] IS NULL THEN 0 ELSE 1 END) = 1");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionBidPrices_BoqItemId",
                table: "SupervisionBidPrices",
                column: "BoqItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionBids_Awarded",
                table: "SupervisionBids",
                column: "TenderId",
                unique: true,
                filter: "[Status] = 6");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionBids_ContractorId",
                table: "SupervisionBids",
                column: "ContractorId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionBids_ReceivedByUserId",
                table: "SupervisionBids",
                column: "ReceivedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionBids_TenderId_ContractorId",
                table: "SupervisionBids",
                columns: new[] { "TenderId", "ContractorId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionBids_TenderId_Sequence",
                table: "SupervisionBids",
                columns: new[] { "TenderId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionBidScores_CriterionId",
                table: "SupervisionBidScores",
                column: "CriterionId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionChecklistAnswers_BidId_ItemId",
                table: "SupervisionChecklistAnswers",
                columns: new[] { "BidId", "ItemId" },
                unique: true,
                filter: "[BidId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionChecklistAnswers_ContractId_ItemId",
                table: "SupervisionChecklistAnswers",
                columns: new[] { "ContractId", "ItemId" },
                unique: true,
                filter: "[ContractId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionChecklistAnswers_ItemId",
                table: "SupervisionChecklistAnswers",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionChecklistItems_List_Text",
                table: "SupervisionChecklistItems",
                columns: new[] { "List", "Text" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionComplaints_ContractorId",
                table: "SupervisionComplaints",
                column: "ContractorId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionComplaints_CreatedByUserId",
                table: "SupervisionComplaints",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionComplaints_DecidedByUserId",
                table: "SupervisionComplaints",
                column: "DecidedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionComplaints_TenderId_Decision",
                table: "SupervisionComplaints",
                columns: new[] { "TenderId", "Decision" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionTenderAwards_BidId",
                table: "SupervisionTenderAwards",
                column: "BidId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionTenderAwards_ReserveBidId",
                table: "SupervisionTenderAwards",
                column: "ReserveBidId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionTenderAwards_SessionDocumentId",
                table: "SupervisionTenderAwards",
                column: "SessionDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionTenderCriteria_TenderId_Phase_SortOrder",
                table: "SupervisionTenderCriteria",
                columns: new[] { "TenderId", "Phase", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionTenderItems_BoqItemId",
                table: "SupervisionTenderItems",
                column: "BoqItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionTenders_CreatedByUserId",
                table: "SupervisionTenders",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionTenders_Number",
                table: "SupervisionTenders",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionTenders_PreviousTenderId",
                table: "SupervisionTenders",
                column: "PreviousTenderId",
                unique: true,
                filter: "[PreviousTenderId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionTenders_ProjectId_Status",
                table: "SupervisionTenders",
                columns: new[] { "ProjectId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionTenders_Status",
                table: "SupervisionTenders",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionTenderSessions_CommitteeDocumentId",
                table: "SupervisionTenderSessions",
                column: "CommitteeDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_SupervisionTenderSessions_RecommendedBidId",
                table: "SupervisionTenderSessions",
                column: "RecommendedBidId");

            migrationBuilder.AddForeignKey(
                name: "FK_SupervisionAttachments_SupervisionBids_BidId",
                table: "SupervisionAttachments",
                column: "BidId",
                principalTable: "SupervisionBids",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SupervisionAttachments_SupervisionTenders_TenderId",
                table: "SupervisionAttachments",
                column: "TenderId",
                principalTable: "SupervisionTenders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SupervisionContracts_SupervisionTenders_TenderId",
                table: "SupervisionContracts",
                column: "TenderId",
                principalTable: "SupervisionTenders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SupervisionDocuments_Branches_BranchId",
                table: "SupervisionDocuments",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SupervisionDocuments_SupervisionTenders_TenderId",
                table: "SupervisionDocuments",
                column: "TenderId",
                principalTable: "SupervisionTenders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SupervisionGuarantees_SupervisionBids_BidId",
                table: "SupervisionGuarantees",
                column: "BidId",
                principalTable: "SupervisionBids",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // أوصاف صلاحيات المراحل السابقة التي زاد عليها ما أضافته هذه المرحلة (البذّار لا يحدّث الأوصاف)
            migrationBuilder.Sql(@"
UPDATE Permissions SET Description = N'تعديل إعدادات الإشراف: الغرامة والتأمين والمحتجز وحد أوامر التغيير ومهل التنبيه وقيم التعاقد (مدة الإعلان وعلامات النجاح والأوزان) — تُنسخ إلى العقود وعمليات التعاقد الجديدة ولا تغيّر القائمة (فرعه)' WHERE Name = N'EditSupervisionSettings';
UPDATE Permissions SET Description = N'حذف مقاول لا عقد له ولا عرض في عملية تعاقد (السجل المشترك كله)' WHERE Name = N'DeleteSupervisionContractor';
UPDATE Permissions SET Description = N'حذف مشروع إشراف بلا عمليات تعاقد ولا عقود ولا جدول كميات ولا وثائق ولا مرفقات (مشاريع فرعه)' WHERE Name = N'DeleteSupervisionProject';
UPDATE Permissions SET Description = N'رؤية الأسعار التقديرية في جدول الكميات والكلفة التقديرية لعمليات التعاقد (مشاريع فرعه)' WHERE Name = N'ViewSupervisionEstimatedPrices';
UPDATE Permissions SET Description = N'حذف نسخة من جدول الكميات لا بنود عقد ولا عملية تعاقد مربوطة بها (مشاريع فرعه)' WHERE Name = N'DeleteSupervisionBoq';
UPDATE Permissions SET Description = N'إضافة عقد مع مقاول إلى مشروع إشراف، أو إنشاؤه من ترسية عملية تعاقد، واستلام إشعار الترسية (مشاريع فرعه)' WHERE Name = N'CreateSupervisionContract';
UPDATE Permissions SET Description = N'تعديل عقد قيد الإعداد وبنوده وبطاقة التحقق قبل توقيعه، ومرفقات العقود، واستلام تنبيهات مدة العقد ومباشرته وانتهاء أعماله ونتيجة استلامه حين لا متابع للمشروع (مشاريع فرعه)' WHERE Name = N'EditSupervisionContract';
UPDATE Permissions SET Description = N'عرض تأمينات العقود وعروض التعاقد وكفالاتها (مشاريع فرعه)' WHERE Name = N'ViewSupervisionGuarantees';
UPDATE Permissions SET Description = N'إضافة تأمين أو كفالة إلى عقد، أو تأمين أولي إلى عرض في عملية تعاقد (مشاريع فرعه)' WHERE Name = N'CreateSupervisionGuarantee';
UPDATE Permissions SET Description = N'الإفراج عن كفالة أو مصادرتها أو التراجع عن القرار، بتاريخه وسببه، واستلام إشعار استلام العقد نهائياً وإشعار انتهاء عملية تعاقد وفيها تأمينات محجوزة (مشاريع فرعه)' WHERE Name = N'DecideSupervisionGuarantee';
UPDATE Permissions SET Description = N'عرض وثائق الإشراف: لجان التنفيذ والاستلام وفض العروض وإخطارات الترسية واستلام المواقع وأوامر المباشرة وكتب انتهاء الأعمال وكتب الأرشيف (مشاريع فرعه)' WHERE Name = N'ViewSupervisionDocuments';
UPDATE Permissions SET Description = N'إضافة مسودة وثيقة إشراف، ومنها قرارات لجان الاستلام وفض العروض وإخطارات الترسية (مشاريع فرعه)' WHERE Name = N'CreateSupervisionDocument';
UPDATE Permissions SET Description = N'تعديل مسودة وثيقة إشراف، ومرفقات الوثائق، وإرسال قرارات اللجان وإخطارات الترسية للتوقيع (مشاريع فرعه)' WHERE Name = N'EditSupervisionDocument';
UPDATE Permissions SET Description = N'أرشفة وثيقة موقّعة من أي نوع يراه وتثبيت أثرها على العقد (المباشرة وانتهاء الأعمال والكميات والاستلام) أو على عملية التعاقد (نتائج الفض والترسية)، وإعادتها إلى مسودة بسبب ولو كانت بانتظار التواقيع (مشاريع فرعه)' WHERE Name = N'ArchiveSupervisionDocument';
UPDATE Permissions SET Description = N'توقيع وثائق التعاقد والاستلام والغرامات والتقييمات بصفة رئيس الفرع، بعد من قبله (مشاريع فرعه)' WHERE Name = N'SignSupervisionAsBranchHead';
UPDATE Permissions SET Description = N'توقيع محاضر الفض وكتب الترسية وإخطاراتها وكتب الغرامة ومخالصة الاستلام المؤقت بصفة العقود (مشاريع فرعه)' WHERE Name = N'SignSupervisionAsContracts';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // ما أدخلته المرحلة 4 في جداول المراحل قبلها: وثائق التعاقد وتأميناته ومرفقاته (ملفاتها يزيلها المنظّف)، وسجلها وإشعاراتها
            // وأرقامها وصلاحياتها. العقود المنشأة من ترسية تبقى عقوداً
            migrationBuilder.Sql(@"
DELETE FROM SupervisionActivityLogs WHERE EntityType IN (10, 11, 12)
    OR (EntityType = 9 AND EntityId IN (SELECT Id FROM SupervisionDocuments WHERE Kind BETWEEN 60 AND 64))
    OR (EntityType = 4 AND EntityId IN (SELECT Id FROM SupervisionGuarantees WHERE BidId IS NOT NULL));
DELETE FROM SupervisionGuarantees WHERE BidId IS NOT NULL;
DELETE FROM SupervisionAttachments WHERE TenderId IS NOT NULL OR BidId IS NOT NULL;
DELETE FROM SupervisionTenderAwards;
DELETE FROM SupervisionTenderSessions;
DELETE FROM SupervisionDocuments WHERE Kind BETWEEN 60 AND 64;
DELETE FROM SupervisionNumberSequences WHERE DocumentKind = 0 OR DocumentKind BETWEEN 60 AND 64;
DELETE FROM Notifications WHERE Type IN (49, 50) OR RelatedEntityType = 'SupervisionTender';
DELETE FROM Permissions WHERE Name IN (
    N'ViewSupervisionTenders', N'CreateSupervisionTender', N'EditSupervisionTender', N'DeleteSupervisionTender',
    N'ApproveSupervisionTender', N'AnnounceSupervisionTender', N'CloseSupervisionTender', N'ViewSupervisionTenderSecretValue',
    N'SetSupervisionTenderSecretValue', N'ReceiveSupervisionBid', N'EvaluateSupervisionBid', N'EnterSupervisionBidPrices',
    N'CreateSupervisionTenderSession', N'EditSupervisionTenderSession', N'DeleteSupervisionTenderSession', N'CreateSupervisionTenderAward',
    N'EditSupervisionTenderAward', N'DeleteSupervisionTenderAward', N'RecordSupervisionComplaint', N'DecideSupervisionComplaint');
UPDATE Permissions SET Description = N'تعديل إعدادات الإشراف: الغرامة والتأمين والمحتجز وحد أوامر التغيير ومهل التنبيه — تُنسخ إلى العقود الجديدة ولا تغيّر القائمة (فرعه)' WHERE Name = N'EditSupervisionSettings';
UPDATE Permissions SET Description = N'حذف مقاول لا عقد له (السجل المشترك كله)' WHERE Name = N'DeleteSupervisionContractor';
UPDATE Permissions SET Description = N'حذف مشروع إشراف بلا عقود ولا جدول كميات ولا وثائق ولا مرفقات (مشاريع فرعه)' WHERE Name = N'DeleteSupervisionProject';
UPDATE Permissions SET Description = N'رؤية الأسعار التقديرية في جدول الكميات (مشاريع فرعه)' WHERE Name = N'ViewSupervisionEstimatedPrices';
UPDATE Permissions SET Description = N'حذف نسخة من جدول الكميات لا بنود عقد مربوطة بها (مشاريع فرعه)' WHERE Name = N'DeleteSupervisionBoq';
UPDATE Permissions SET Description = N'إضافة عقد مع مقاول إلى مشروع إشراف (مشاريع فرعه)' WHERE Name = N'CreateSupervisionContract';
UPDATE Permissions SET Description = N'تعديل عقد قيد الإعداد وبنوده، ومرفقات العقود، واستلام تنبيهات مدة العقد ومباشرته وانتهاء أعماله ونتيجة استلامه حين لا متابع للمشروع (مشاريع فرعه)' WHERE Name = N'EditSupervisionContract';
UPDATE Permissions SET Description = N'عرض تأمينات العقود وكفالاتها (مشاريع فرعه)' WHERE Name = N'ViewSupervisionGuarantees';
UPDATE Permissions SET Description = N'إضافة تأمين أو كفالة إلى عقد (مشاريع فرعه)' WHERE Name = N'CreateSupervisionGuarantee';
UPDATE Permissions SET Description = N'الإفراج عن كفالة أو مصادرتها أو التراجع عن القرار، بتاريخه وسببه، واستلام إشعار استلام العقد نهائياً (مشاريع فرعه)' WHERE Name = N'DecideSupervisionGuarantee';
UPDATE Permissions SET Description = N'عرض وثائق الإشراف: لجان التنفيذ والاستلام واستلام المواقع وأوامر المباشرة وكتب انتهاء الأعمال وكتب الأرشيف (مشاريع فرعه)' WHERE Name = N'ViewSupervisionDocuments';
UPDATE Permissions SET Description = N'إضافة مسودة وثيقة إشراف، ومنها قرارات لجان الاستلام (مشاريع فرعه)' WHERE Name = N'CreateSupervisionDocument';
UPDATE Permissions SET Description = N'تعديل مسودة وثيقة إشراف، ومرفقات الوثائق، وإرسال قرارات لجان الاستلام للتوقيع (مشاريع فرعه)' WHERE Name = N'EditSupervisionDocument';
UPDATE Permissions SET Description = N'أرشفة وثيقة موقّعة من أي نوع يراه وتثبيت أثرها على العقد (المباشرة وانتهاء الأعمال والكميات والاستلام)، وإعادتها إلى مسودة بسبب ولو كانت بانتظار التواقيع (مشاريع فرعه)' WHERE Name = N'ArchiveSupervisionDocument';
UPDATE Permissions SET Description = N'توقيع وثائق الاستلام والغرامات والتقييمات بصفة رئيس الفرع، بعد من قبله (مشاريع فرعه)' WHERE Name = N'SignSupervisionAsBranchHead';
UPDATE Permissions SET Description = N'توقيع كتب الغرامة ومخالصة الاستلام المؤقت بصفة العقود (مشاريع فرعه)' WHERE Name = N'SignSupervisionAsContracts';");

            migrationBuilder.DropForeignKey(
                name: "FK_SupervisionAttachments_SupervisionBids_BidId",
                table: "SupervisionAttachments");

            migrationBuilder.DropForeignKey(
                name: "FK_SupervisionAttachments_SupervisionTenders_TenderId",
                table: "SupervisionAttachments");

            migrationBuilder.DropForeignKey(
                name: "FK_SupervisionContracts_SupervisionTenders_TenderId",
                table: "SupervisionContracts");

            migrationBuilder.DropForeignKey(
                name: "FK_SupervisionDocuments_Branches_BranchId",
                table: "SupervisionDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_SupervisionDocuments_SupervisionTenders_TenderId",
                table: "SupervisionDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_SupervisionGuarantees_SupervisionBids_BidId",
                table: "SupervisionGuarantees");

            migrationBuilder.DropTable(
                name: "SupervisionBidPrices");

            migrationBuilder.DropTable(
                name: "SupervisionBidScores");

            migrationBuilder.DropTable(
                name: "SupervisionChecklistAnswers");

            migrationBuilder.DropTable(
                name: "SupervisionComplaints");

            migrationBuilder.DropTable(
                name: "SupervisionTenderAwards");

            migrationBuilder.DropTable(
                name: "SupervisionTenderItems");

            migrationBuilder.DropTable(
                name: "SupervisionTenderCriteria");

            migrationBuilder.DropTable(
                name: "SupervisionChecklistItems");

            migrationBuilder.DropTable(
                name: "SupervisionTenderSessions");

            migrationBuilder.DropTable(
                name: "SupervisionBids");

            migrationBuilder.DropTable(
                name: "SupervisionTenders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionSettings_Contracting",
                table: "SupervisionSettings");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionGuarantees_BidId",
                table: "SupervisionGuarantees");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionGuarantees_OneOwner",
                table: "SupervisionGuarantees");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionDocuments_BranchId_Kind_DocumentDate",
                table: "SupervisionDocuments");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionDocuments_TenderId",
                table: "SupervisionDocuments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionDocuments_Contract",
                table: "SupervisionDocuments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionDocuments_Owner",
                table: "SupervisionDocuments");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionContracts_TenderId",
                table: "SupervisionContracts");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionAttachments_BidId",
                table: "SupervisionAttachments");

            migrationBuilder.DropIndex(
                name: "IX_SupervisionAttachments_TenderId",
                table: "SupervisionAttachments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionAttachments_OneOwner",
                table: "SupervisionAttachments");

            migrationBuilder.DropColumn(
                name: "CommitteeValidityMonths",
                table: "SupervisionSettings");

            migrationBuilder.DropColumn(
                name: "DocsPassScore",
                table: "SupervisionSettings");

            migrationBuilder.DropColumn(
                name: "MinAnnouncementDays",
                table: "SupervisionSettings");

            migrationBuilder.DropColumn(
                name: "ObjectionDays",
                table: "SupervisionSettings");

            migrationBuilder.DropColumn(
                name: "OfferValidityDays",
                table: "SupervisionSettings");

            migrationBuilder.DropColumn(
                name: "TechnicalPassScore",
                table: "SupervisionSettings");

            migrationBuilder.DropColumn(
                name: "TechnicalWeightPercent",
                table: "SupervisionSettings");

            migrationBuilder.DropColumn(
                name: "BidId",
                table: "SupervisionGuarantees");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "SupervisionDocuments");

            migrationBuilder.DropColumn(
                name: "TenderId",
                table: "SupervisionDocuments");

            migrationBuilder.DropColumn(
                name: "ValidUntil",
                table: "SupervisionDocuments");

            migrationBuilder.DropColumn(
                name: "TenderId",
                table: "SupervisionContracts");

            migrationBuilder.DropColumn(
                name: "BidId",
                table: "SupervisionAttachments");

            migrationBuilder.DropColumn(
                name: "TenderId",
                table: "SupervisionAttachments");

            migrationBuilder.AlterColumn<int>(
                name: "ProjectId",
                table: "SupervisionDocuments",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionGuarantees_OneOwner",
                table: "SupervisionGuarantees",
                sql: "(CASE WHEN [ContractId] IS NULL THEN 0 ELSE 1 END) = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionDocuments_Contract",
                table: "SupervisionDocuments",
                sql: "[Kind] IN (1, 2, 9, 10, 11, 12) OR [ContractId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionAttachments_OneOwner",
                table: "SupervisionAttachments",
                sql: "(CASE WHEN [ProjectId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ContractId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ContractorId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [GuaranteeId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [DocumentId] IS NULL THEN 0 ELSE 1 END) = 1");
        }
    }
}
