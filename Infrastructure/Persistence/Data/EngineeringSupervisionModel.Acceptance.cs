using Domain.Entities.EngineeringSupervision;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Data
{
    /// <summary>المرحلة 3: محاضر الاستلام ومطابقة الكشوف وتسليم الاستثمار والغرامة وتقييم المقاول — تفاصيل بمفتاح وثيقتها</summary>
    internal static partial class EngineeringSupervisionModel
    {
        private static void Acceptances(ModelBuilder builder)
        {
            // ==================== الاستلام وتسليم الاستثمار ====================
            builder.Entity<SupervisionAcceptance>(e =>
            {
                e.HasKey(x => x.DocumentId);
                e.Property(x => x.DocumentId).ValueGeneratedNever();
                e.Property(x => x.InspectionDate).HasColumnType("date");
                e.Property(x => x.Result).HasConversion<int>();
                e.Property(x => x.CommitteeNotes).HasMaxLength(4000);
                e.Property(x => x.WarrantyStart).HasColumnType("date");
                e.Property(x => x.WarrantyEnd).HasColumnType("date");
                e.Property(x => x.ClaimNumber).HasMaxLength(50);
                e.Property(x => x.ClaimDate).HasColumnType("date");
                e.Property(x => x.ContractorSignerName).HasMaxLength(150);
                e.Property(x => x.OwnerDelegateName).HasMaxLength(150);
                e.HasOne(x => x.Document).WithOne(d => d.Acceptance).HasForeignKey<SupervisionAcceptance>(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.CommitteeDocument).WithMany().HasForeignKey(x => x.CommitteeDocumentId).OnDelete(DeleteBehavior.Restrict);
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionAcceptances_Warranty",
                    "[WarrantyEnd] IS NULL OR ([WarrantyStart] IS NOT NULL AND [WarrantyEnd] >= [WarrantyStart])"));
            });

            builder.Entity<SupervisionInvestmentHandover>(e =>
            {
                e.HasKey(x => x.DocumentId);
                e.Property(x => x.DocumentId).ValueGeneratedNever();
                e.Property(x => x.Works).IsRequired();
                e.Property(x => x.DelivererName).HasMaxLength(150);
                e.Property(x => x.DelivererTitle).HasMaxLength(150);
                e.Property(x => x.ReceiverName).HasMaxLength(150);
                e.Property(x => x.ReceiverTitle).HasMaxLength(150);
                e.HasOne(x => x.Document).WithOne(d => d.InvestmentHandover).HasForeignKey<SupervisionInvestmentHandover>(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
            });

            // ==================== مطابقة الكشوف ====================
            builder.Entity<SupervisionPriceMatch>(e =>
            {
                e.HasKey(x => x.DocumentId);
                e.Property(x => x.DocumentId).ValueGeneratedNever();
                e.Property(x => x.FinalStatementNumber).HasMaxLength(50);
                e.Property(x => x.FinalStatementDate).HasColumnType("date");
                e.HasOne(x => x.Document).WithOne(d => d.PriceMatch).HasForeignKey<SupervisionPriceMatch>(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.QuantityReport).WithMany().HasForeignKey(x => x.QuantityReportId).OnDelete(DeleteBehavior.Restrict);
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionPriceMatches_Statements", "[StatementsCount] >= 0"));
            });

            builder.Entity<SupervisionPriceMatchLine>(e =>
            {
                e.Property(x => x.StatementsQuantity).HasPrecision(18, 3);
                e.Property(x => x.ApprovedQuantity).HasPrecision(18, 3);
                e.Property(x => x.UnitPrice).HasPrecision(18, 2);
                e.Property(x => x.Note).HasMaxLength(500);
                e.HasOne(x => x.Match).WithMany(m => m.Lines).HasForeignKey(x => x.MatchId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.ContractItem).WithMany().HasForeignKey(x => x.ContractItemId).OnDelete(DeleteBehavior.Restrict);
                // البند مرة واحدة في المطابقة
                e.HasIndex(x => new { x.MatchId, x.ContractItemId }).IsUnique();
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionPriceMatchLines_Values",
                    "[StatementsQuantity] >= 0 AND [ApprovedQuantity] >= 0 AND [UnitPrice] >= 0"));
            });

            // ==================== الغرامة ====================
            builder.Entity<SupervisionPenalty>(e =>
            {
                e.HasKey(x => x.DocumentId);
                e.Property(x => x.DocumentId).ValueGeneratedNever();
                e.Property(x => x.DelayFrom).HasColumnType("date");
                e.Property(x => x.DelayTo).HasColumnType("date");
                e.Property(x => x.DailyPercent).HasPrecision(7, 4);
                e.Property(x => x.CapPercent).HasPrecision(5, 2);
                e.Property(x => x.AppliedPercent).HasPrecision(7, 4);
                e.Property(x => x.ContractValue).HasPrecision(18, 2);
                e.Property(x => x.StatementsTotal).HasPrecision(18, 2);
                e.Property(x => x.BaseAmount).HasPrecision(18, 2);
                e.Property(x => x.Amount).HasPrecision(18, 2);
                e.HasOne(x => x.Document).WithOne(d => d.Penalty).HasForeignKey<SupervisionPenalty>(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionPenalties_Values",
                    "[AppliedPercent] BETWEEN 0 AND [CapPercent] AND [FridayDays] >= 0 AND [JustifiedDays] >= 0 " +
                    "AND [CalendarDays] >= [FridayDays] + [JustifiedDays] AND [BaseAmount] >= 0 AND [Amount] >= 0"));
            });

            // ==================== تقييم المقاول ====================
            builder.Entity<SupervisionEvaluation>(e =>
            {
                e.HasKey(x => x.DocumentId);
                e.Property(x => x.DocumentId).ValueGeneratedNever();
                e.Property(x => x.SiteEngineerName).HasMaxLength(150);
                e.Property(x => x.SupervisingEngineerName).HasMaxLength(150);
                e.Property(x => x.Recommendation).HasConversion<int>();
                e.HasOne(x => x.Document).WithOne(d => d.Evaluation).HasForeignKey<SupervisionEvaluation>(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<SupervisionEvaluationScore>(e =>
            {
                e.HasKey(x => new { x.EvaluationId, x.CriterionId });
                e.HasOne(x => x.Evaluation).WithMany(v => v.Scores).HasForeignKey(x => x.EvaluationId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Criterion).WithMany().HasForeignKey(x => x.CriterionId).OnDelete(DeleteBehavior.Restrict);
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionEvaluationScores_Score", "[Score] BETWEEN 1 AND 5"));
            });

            builder.Entity<SupervisionEvaluationCriterion>(e =>
            {
                e.Property(x => x.AxisTitle).HasMaxLength(150).IsRequired();
                e.Property(x => x.Text).HasMaxLength(200).IsRequired();
                e.ToTable("SupervisionEvaluationCriteria");
                e.HasData(EvaluationCard());
            });
        }

        /// <summary>بنود «بطاقة تقييم أداء المقاول» كما هي في نموذجهم: 29 بنداً في عشرة محاور</summary>
        private static SupervisionEvaluationCriterion[] EvaluationCard()
        {
            (string Axis, string[] Items)[] card =
            [
                ("جودة التنفيذ الفني", ["الالتزام بالمخططات / المواصفات الفنية", "جودة التشطيبات / دقة التنفيذ", "معالجة الملاحظات الفنية / العيوب", "الالتزام بدفاتر الشروط العامة والخاصة"]),
                ("سرعة الإنجاز والالتزام بالبرنامج الزمني", ["الالتزام بالبرنامج الزمني المعتمد", "سرعة الاستجابة لتسريع الأعمال عند الطلب", "إدارة التأخيرات ومعالجتها"]),
                ("تنظيم العمل وإدارة الكشوف", ["دقة تنظيم كشوف الكميات / المستخلصات", "التزامه بالدورات المستندية / الاعتمادات", "وضوح التقارير والمتابعة"]),
                ("متابعة المواد وإدارة المستودعات", ["مطابقة المواد (الموردة) للمواصفات المعتمدة", "تنظيم التخزين والحفاظ على المواد", "التنسيق لتأمين المواد"]),
                ("المرونة والتعاون مع جهاز الإشراف", ["الاستجابة لتعليمات مهندس الموقع", "التعاون مع المهندس مشرف القطاع", "حل الخلافات الفنية بروح مهنية"]),
                ("الملاءة المالية", ["القدرة على تمويل الأعمال دون تعثر", "انتظام دفع مستحقات العمال والموردين", "عدم التسبب بتوقف الأعمال لأسباب مالية"]),
                ("الأمانة وكفاءة الفريق", ["الأمانة في الكشوف والكميات", "الالتزام الأخلاقي والتعاقدي", "كفاءة الفريق الفني"]),
                ("المساحات ودفاتر المساحة", ["التزام المقاول في إعداد دفتر المساحة", "الكميات المرفوعة مطابقة للواقع", "اتفاق المقاول مع الورشات محددة مسبقاً"]),
                ("إدارة السلامة والصحة المهنية", ["الالتزام بأدوات ومعدات السلامة", "الالتزام بخطة السلامة والصحة المهنية"]),
                ("إدارة التكاليف والتغييرات", ["إدارة التغييرات والمطالبات", "إدارة التكاليف الإضافية"])
            ];
            return card.SelectMany((axis, a) => axis.Items.Select(text => (Number: a + 1, axis.Axis, Text: text)))
                .Select((x, i) => new SupervisionEvaluationCriterion
                {
                    Id = i + 1,
                    AxisNumber = x.Number,
                    AxisTitle = x.Axis,
                    Text = x.Text,
                    SortOrder = i + 1,
                    IsActive = true
                }).ToArray();
        }
    }
}
