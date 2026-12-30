using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Data
{
    /// <summary>المرحلة 4: عمليات التعاقد وعروضها ومحاضر فضها وترسيتها وتظلماتها وقائمتا التحقق</summary>
    internal static partial class EngineeringSupervisionModel
    {
        private static void Contracting(ModelBuilder builder)
        {
            // ==================== العملية وبنودها ومعاييرها ====================
            builder.Entity<SupervisionTender>(e =>
            {
                e.Property(x => x.Number).HasMaxLength(30).IsRequired();
                e.Property(x => x.Title).HasMaxLength(200).IsRequired();
                e.Property(x => x.Scope).HasMaxLength(2000);
                e.Property(x => x.Path).HasConversion<int>();
                e.Property(x => x.Status).HasConversion<int>();
                e.Property(x => x.RequestingParty).HasMaxLength(200).IsRequired();
                e.Property(x => x.Justification).HasMaxLength(2000);
                e.Property(x => x.BudgetLine).HasMaxLength(100);
                e.Property(x => x.ReservationNumber).HasMaxLength(50);
                e.Property(x => x.ReservedAmount).HasPrecision(18, 2);
                e.Property(x => x.Currency).HasConversion<int>();
                e.Property(x => x.EstimatedValue).HasPrecision(18, 2);
                e.Property(x => x.SecretValue).HasPrecision(18, 2);
                e.Property(x => x.InitialGuaranteeAmount).HasPrecision(18, 2);
                Terms(e);
                e.Property(x => x.PaymentTerms).HasMaxLength(1000);
                e.Property(x => x.DocsPassScore).HasPrecision(5, 2);
                e.Property(x => x.TechnicalPassScore).HasPrecision(5, 2);
                e.Property(x => x.TechnicalWeightPercent).HasPrecision(5, 2);
                e.Property(x => x.AnnouncementNumber).HasMaxLength(50);
                e.Property(x => x.ReceivingPlace).HasMaxLength(300);
                e.Property(x => x.InquiryContact).HasMaxLength(200);
                e.Property(x => x.ShortPeriodReason).HasMaxLength(500);
                e.Property(x => x.ObjectionEndsOn).HasColumnType("date");
                e.Property(x => x.AwardDeadline).HasColumnType("date");
                e.Property(x => x.ClosingReason).HasMaxLength(1000);
                e.Property(x => x.ClosingCause).HasConversion<int?>();
                e.Property(x => x.RowVersion).IsRowVersion();
                e.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.PreviousTender).WithMany().HasForeignKey(x => x.PreviousTenderId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => x.Number).IsUnique();
                e.HasIndex(x => new { x.ProjectId, x.Status });
                // تُعاد طرح العملية الفاشلة مرة واحدة، ثم يُعاد طرح إعادتها إن فشلت
                e.HasIndex(x => x.PreviousTenderId).IsUnique().HasFilter("[PreviousTenderId] IS NOT NULL");
                // التنبيه الدوري: عمليات في مهلة استلامها أو ترسيتها
                e.HasIndex(x => x.Status);
                e.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_SupervisionTenders_Percents", Percents);
                    t.HasCheckConstraint("CK_SupervisionTenders_Values",
                        "[MaxDurationDays] > 0 AND [OfferValidityDays] >= 0 AND [WarrantyMonths] >= 0 AND [InitialGuaranteeAmount] >= 0 AND [DocsPassScore] >= 0 AND [Attempt] > 0 " +
                        "AND ([TechnicalPassScore] IS NULL OR [TechnicalPassScore] >= 0) AND ([TechnicalWeightPercent] IS NULL OR [TechnicalWeightPercent] BETWEEN 0 AND 100) " +
                        "AND ([ReservedAmount] IS NULL OR [ReservedAmount] >= 0) AND ([EstimatedValue] IS NULL OR [EstimatedValue] > 0) AND ([SecretValue] IS NULL OR [SecretValue] > 0)");
                    // ما أُعلن (3 فأكثر) بمدة تقديمه؛ والفاشلة والملغاة قد لا تكون أُعلنت
                    t.HasCheckConstraint("CK_SupervisionTenders_Period",
                        "([Status] NOT BETWEEN 3 AND 9 OR ([OpensAt] IS NOT NULL AND [ClosesAt] IS NOT NULL)) AND ([ClosesAt] IS NULL OR [ClosesAt] > [OpensAt])");
                    t.HasCheckConstraint("CK_SupervisionTenders_Closing", "[Status] NOT IN (10, 11) OR [ClosingReason] IS NOT NULL");
                });
            });

            builder.Entity<SupervisionTenderItem>(e =>
            {
                e.HasKey(x => new { x.TenderId, x.BoqItemId });
                e.Property(x => x.Quantity).HasPrecision(18, 3);
                e.HasOne(x => x.Tender).WithMany(t => t.Items).HasForeignKey(x => x.TenderId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.BoqItem).WithMany().HasForeignKey(x => x.BoqItemId).OnDelete(DeleteBehavior.Restrict);
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionTenderItems_Quantity", "[Quantity] > 0"));
            });

            builder.Entity<SupervisionTenderCriterion>(e =>
            {
                e.Property(x => x.Phase).HasConversion<int>();
                e.Property(x => x.Title).HasMaxLength(200).IsRequired();
                e.Property(x => x.MaxScore).HasPrecision(5, 2);
                e.HasOne(x => x.Tender).WithMany(t => t.Criteria).HasForeignKey(x => x.TenderId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => new { x.TenderId, x.Phase, x.SortOrder });
                e.ToTable("SupervisionTenderCriteria", t => t.HasCheckConstraint("CK_SupervisionTenderCriteria_Values", "[MaxScore] > 0 AND [Phase] IN (1, 2)"));
            });

            // ==================== العروض ====================
            builder.Entity<SupervisionBid>(e =>
            {
                e.Property(x => x.DeliveredBy).HasMaxLength(150);
                e.Property(x => x.Notes).HasMaxLength(500);
                e.Property(x => x.Status).HasConversion<int>();
                e.Property(x => x.ExclusionReason).HasMaxLength(500);
                e.Property(x => x.DocsScore).HasPrecision(7, 2);
                e.Property(x => x.TechnicalScore).HasPrecision(7, 2);
                e.Property(x => x.Price).HasPrecision(18, 2);
                e.Property(x => x.OfferNotes).HasMaxLength(1000);
                e.Property(x => x.RowVersion).IsRowVersion();
                e.HasOne(x => x.Tender).WithMany(t => t.Bids).HasForeignKey(x => x.TenderId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Contractor).WithMany().HasForeignKey(x => x.ContractorId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.ReceivedBy).WithMany().HasForeignKey(x => x.ReceivedByUserId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.TenderId, x.ContractorId }).IsUnique();
                e.HasIndex(x => new { x.TenderId, x.Sequence }).IsUnique();
                // فائز واحد (6 = مرسى عليه)
                e.HasIndex(x => x.TenderId, "IX_SupervisionBids_Awarded").IsUnique().HasFilter("[Status] = 6");
                e.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_SupervisionBids_Values",
                        "([Price] IS NULL OR [Price] > 0) AND ([DurationDays] IS NULL OR [DurationDays] > 0) AND ([DocsScore] IS NULL OR [DocsScore] >= 0) " +
                        "AND ([TechnicalScore] IS NULL OR [TechnicalScore] >= 0) AND [Sequence] > 0");
                    // المستبعد (3) والراسب (5) والمنسحب (9) بسبب، والفائز (6) بسعر
                    t.HasCheckConstraint("CK_SupervisionBids_Outcome",
                        "([Status] NOT IN (3, 5, 9) OR [ExclusionReason] IS NOT NULL) AND ([Status] <> 6 OR [Price] IS NOT NULL)");
                });
            });

            builder.Entity<SupervisionBidScore>(e =>
            {
                e.HasKey(x => new { x.BidId, x.CriterionId });
                e.Property(x => x.Score).HasPrecision(5, 2);
                e.Property(x => x.Note).HasMaxLength(300);
                e.HasOne(x => x.Bid).WithMany(b => b.Scores).HasForeignKey(x => x.BidId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Criterion).WithMany().HasForeignKey(x => x.CriterionId).OnDelete(DeleteBehavior.Restrict);
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionBidScores_Score", "[Score] >= 0"));
            });

            builder.Entity<SupervisionBidPrice>(e =>
            {
                e.HasKey(x => new { x.BidId, x.BoqItemId });
                e.Property(x => x.UnitPrice).HasPrecision(18, 2);
                e.HasOne(x => x.Bid).WithMany(b => b.Prices).HasForeignKey(x => x.BidId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.BoqItem).WithMany().HasForeignKey(x => x.BoqItemId).OnDelete(DeleteBehavior.Restrict);
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionBidPrices_Price", "[UnitPrice] >= 0"));
            });

            // ==================== المحاضر والترسية ====================
            builder.Entity<SupervisionTenderSession>(e =>
            {
                e.HasKey(x => x.DocumentId);
                e.Property(x => x.DocumentId).ValueGeneratedNever();
                e.Property(x => x.Phase).HasConversion<int>();
                e.Property(x => x.Place).HasMaxLength(200);
                e.Property(x => x.ObserverName).HasMaxLength(150);
                e.HasOne(x => x.Document).WithOne(d => d.Session).HasForeignKey<SupervisionTenderSession>(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.CommitteeDocument).WithMany().HasForeignKey(x => x.CommitteeDocumentId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.RecommendedBid).WithMany().HasForeignKey(x => x.RecommendedBidId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<SupervisionTenderSessionResult>(e =>
            {
                e.HasKey(x => new { x.SessionDocumentId, x.BidId });
                e.Property(x => x.Status).HasConversion<int>();
                e.Property(x => x.ExclusionReason).HasMaxLength(500);
                e.Property(x => x.DocsScore).HasPrecision(7, 2);
                e.Property(x => x.TechnicalScore).HasPrecision(7, 2);
                e.Property(x => x.Price).HasPrecision(18, 2);
                e.Property(x => x.TechnicalPercent).HasPrecision(7, 2);
                e.Property(x => x.FinancialPercent).HasPrecision(7, 2);
                e.Property(x => x.FinalPercent).HasPrecision(7, 2);
                e.Property(x => x.GuaranteeHeld).HasPrecision(18, 2);
                e.HasOne(x => x.Session).WithMany(s => s.Results).HasForeignKey(x => x.SessionDocumentId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Bid).WithMany().HasForeignKey(x => x.BidId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<SupervisionTenderAward>(e =>
            {
                e.HasKey(x => x.DocumentId);
                e.Property(x => x.DocumentId).ValueGeneratedNever();
                e.Property(x => x.Value).HasPrecision(18, 2);
                e.HasOne(x => x.Document).WithOne(d => d.Award).HasForeignKey<SupervisionTenderAward>(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Session).WithMany().HasForeignKey(x => x.SessionDocumentId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Bid).WithMany().HasForeignKey(x => x.BidId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.ReserveBid).WithMany().HasForeignKey(x => x.ReserveBidId).OnDelete(DeleteBehavior.Restrict);
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionTenderAwards_Values",
                    "[Value] > 0 AND [DurationDays] > 0 AND ([ReserveBidId] IS NULL OR [ReserveBidId] <> [BidId])"));
            });

            builder.Entity<SupervisionComplaint>(e =>
            {
                e.Property(x => x.FiledAt).HasColumnType("date");
                e.Property(x => x.Text).HasMaxLength(2000).IsRequired();
                e.Property(x => x.Decision).HasConversion<int>();
                e.Property(x => x.DecisionNote).HasMaxLength(1000);
                e.Property(x => x.DecidedAt).HasColumnType("date");
                e.Property(x => x.RowVersion).IsRowVersion();
                e.HasOne(x => x.Tender).WithMany().HasForeignKey(x => x.TenderId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Contractor).WithMany().HasForeignKey(x => x.ContractorId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.DecidedBy).WithMany().HasForeignKey(x => x.DecidedByUserId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.TenderId, x.Decision });
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionComplaints_Decision",
                    "[Decision] = 1 OR ([DecisionNote] IS NOT NULL AND [DecidedAt] IS NOT NULL AND [DecidedByUserId] IS NOT NULL)"));
            });

            // ==================== قائمتا التحقق ====================
            builder.Entity<SupervisionChecklistItem>(e =>
            {
                e.Property(x => x.List).HasConversion<int>();
                e.Property(x => x.Text).HasMaxLength(200).IsRequired();
                e.HasIndex(x => new { x.List, x.Text }).IsUnique();
                e.HasData(Checklists());
            });

            builder.Entity<SupervisionChecklistAnswer>(e =>
            {
                e.Property(x => x.Note).HasMaxLength(300);
                e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Bid).WithMany(b => b.Answers).HasForeignKey(x => x.BidId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Contract).WithMany(c => c.Answers).HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => new { x.BidId, x.ItemId }).IsUnique().HasFilter("[BidId] IS NOT NULL");
                e.HasIndex(x => new { x.ContractId, x.ItemId }).IsUnique().HasFilter("[ContractId] IS NOT NULL");
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionChecklistAnswers_OneOwner", ExactlyOne("BidId", "ContractId")));
            });
        }

        /// <summary>بنود «بطاقة التحقق من متطلبات المقاول» و«بطاقة التحقق قبل توقيع العقد» كما هي في نماذجهم</summary>
        private static SupervisionChecklistItem[] Checklists()
        {
            string[] contractor =
            [
                "صورة لا حكم عليه لم تتجاوز 3 أشهر", "صورة هوية", "سجل تجاري أو صناعي", "عضوية مقاولين", "ملاءة مالية متناسبة مع المشروع",
                "تقييم سابق للمقاول", "عمل سابق مع إدارة الإنشاءات", "عمل سابق مشابه (تُحدد الجهة)", "كادر فني هندسي"
            ];
            string[] signing =
            [
                "أمر التنفيذ", "مخططات المشروع", "بنود الأعمال", "المواصفات الفنية", "دفتر الشروط", "بطاقة التحقق من متطلبات المقاول",
                "الشروط المالية والحقوقية", "التدقيق من الاستشاري", "محضر اعتماد المقاول", "البرنامج الزمني الأولي"
            ];
            return contractor.Select((text, i) => (List: SupervisionChecklist.ContractorRequirements, Text: text, Order: i + 1))
                .Concat(signing.Select((text, i) => (List: SupervisionChecklist.ContractSigning, Text: text, Order: i + 1)))
                .Select((x, i) => new SupervisionChecklistItem { Id = i + 1, List = x.List, Text = x.Text, SortOrder = x.Order, IsActive = true })
                .ToArray();
        }
    }
}
