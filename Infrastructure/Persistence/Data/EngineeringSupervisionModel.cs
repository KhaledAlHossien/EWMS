using Domain.Entities.EngineeringSupervision;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Data
{
    /// <summary>
    /// تكوين جداول فرع الإشراف الهندسي (التصميم: docs/SUPERVISION_DATABASE.md). القاعدة كالدراسات: Restrict في كل العلاقات
    /// وحراسة الحذف برسالة عربية في الـ handlers؛ وCascade للأجزاء البحتة فقط (بنود جدول الكميات وبنود العقد، وتفاصيل
    /// الوثيقة وأسماؤها وسطورها، والمرفقات وسجل النشاط مع صاحبها).
    /// </summary>
    internal static partial class EngineeringSupervisionModel
    {
        private static string ExactlyOne(params string[] columns) =>
            string.Join(" + ", columns.Select(c => $"(CASE WHEN [{c}] IS NULL THEN 0 ELSE 1 END)")) + " = 1";

        private const string Percents =
            "[DailyPenaltyPercent] BETWEEN 0 AND 100 AND [PenaltyCapPercent] BETWEEN 0 AND 100 " +
            "AND [FinalGuaranteePercent] BETWEEN 0 AND 100 AND [RetentionPercent] BETWEEN 0 AND 100 " +
            "AND [ChangeLimitPercent] BETWEEN 0 AND 100";

        public static void Configure(ModelBuilder builder)
        {
            // ==================== الإعدادات والقوائم ====================
            builder.Entity<SupervisionSettings>(e =>
            {
                e.HasKey(x => x.BranchId);
                e.Property(x => x.BranchId).ValueGeneratedNever();
                Terms(e);
                e.Property(x => x.DocsPassScore).HasPrecision(5, 2);
                e.Property(x => x.TechnicalPassScore).HasPrecision(5, 2);
                e.Property(x => x.TechnicalWeightPercent).HasPrecision(5, 2);
                e.Property(x => x.RowVersion).IsRowVersion();
                e.HasOne(x => x.Branch).WithOne().HasForeignKey<SupervisionSettings>(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.UpdatedBy).WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
                e.ToTable("SupervisionSettings", t =>
                {
                    t.HasCheckConstraint("CK_SupervisionSettings_Percents", Percents);
                    t.HasCheckConstraint("CK_SupervisionSettings_Days",
                        "[WarrantyMonths] >= 0 AND [StaleProjectDays] > 0 AND [VisitEntryDays] > 0 AND [ContractorStartDays] > 0 " +
                        "AND [GuaranteeFirstAlertDays] > [GuaranteeSecondAlertDays] AND [GuaranteeSecondAlertDays] >= 0");
                    t.HasCheckConstraint("CK_SupervisionSettings_Contracting",
                        "[MinAnnouncementDays] >= 0 AND [OfferValidityDays] >= 0 AND [ObjectionDays] >= 0 AND [CommitteeValidityMonths] > 0 AND [StepTargetDays] > 0 " +
                        "AND [DocsPassScore] >= 0 AND [TechnicalPassScore] >= 0 AND [TechnicalWeightPercent] BETWEEN 0 AND 100");
                });
            });

            builder.Entity<SupervisionExecutingBranch>(e =>
            {
                e.Property(x => x.Name).HasMaxLength(100).IsRequired();
                e.Property(x => x.RowVersion).IsRowVersion();
                e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.BranchId, x.Name }).IsUnique();
            });

            builder.Entity<SupervisionContractor>(e =>
            {
                e.Property(x => x.Kind).HasConversion<int>();
                e.Property(x => x.Status).HasConversion<int>();
                e.Property(x => x.Name).HasMaxLength(200).IsRequired();
                e.Property(x => x.CompanyName).HasMaxLength(200);
                e.Property(x => x.NationalId).HasMaxLength(20);
                e.Property(x => x.Phone).HasMaxLength(20);
                e.Property(x => x.Address).HasMaxLength(300);
                e.Property(x => x.Specialty).HasMaxLength(200);
                e.Property(x => x.CommercialRegister).HasMaxLength(50);
                e.Property(x => x.CommercialRegisterExpiry).HasColumnType("date");
                e.Property(x => x.UnionMembership).HasMaxLength(50);
                e.Property(x => x.UnionMembershipExpiry).HasColumnType("date");
                e.Property(x => x.FinancialCapacityUsd).HasPrecision(18, 2);
                e.Property(x => x.StatusReason).HasMaxLength(500);
                e.Property(x => x.StatusDecisionNumber).HasMaxLength(50);
                e.Property(x => x.StatusDecisionDate).HasColumnType("date");
                e.Property(x => x.StatusUntil).HasColumnType("date");
                e.Property(x => x.Notes).HasMaxLength(1000);
                e.Property(x => x.RowVersion).IsRowVersion();
                e.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => x.Name);
                e.HasIndex(x => x.NationalId).IsUnique().HasFilter("[NationalId] IS NOT NULL");
                e.HasIndex(x => x.CommercialRegister).IsUnique().HasFilter("[CommercialRegister] IS NOT NULL");
                // الموقوف والمحروم بسبب دائماً (1 = نشط)
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionContractors_Status", "[Status] = 1 OR [StatusReason] IS NOT NULL"));
            });

            // ==================== المشروع وجدول كمياته ====================
            builder.Entity<SupervisionProject>(e =>
            {
                e.Property(x => x.Code).HasMaxLength(100).IsRequired();
                e.Property(x => x.Name).HasMaxLength(200).IsRequired();
                e.Property(x => x.OwnerName).HasMaxLength(200).IsRequired();
                e.Property(x => x.SubOwnerName).HasMaxLength(200);
                e.Property(x => x.GovernorateCode).HasMaxLength(4).IsRequired();
                e.Property(x => x.Area).HasMaxLength(200);
                e.Property(x => x.WorkType).HasConversion<int>();
                e.Property(x => x.ExecutionOrderNumber).HasMaxLength(50).IsRequired();
                e.Property(x => x.ExecutionOrderDate).HasColumnType("date");
                e.Property(x => x.OwnerContractNumber).HasMaxLength(50);
                e.Property(x => x.OwnerContractDate).HasColumnType("date");
                e.Property(x => x.Status).HasConversion<int>();
                e.Property(x => x.Notes).HasMaxLength(2000);
                e.Property(x => x.RowVersion).IsRowVersion();
                e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.StudyProject).WithMany().HasForeignKey(x => x.StudyProjectId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.ExecutingBranch).WithMany().HasForeignKey(x => x.ExecutingBranchId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Site).WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Follower).WithMany().HasForeignKey(x => x.FollowerUserId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.OwnerBeneficiary).WithMany().HasForeignKey(x => x.OwnerBeneficiaryId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.SubBeneficiary).WithMany().HasForeignKey(x => x.SubBeneficiaryId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
                // مشروع إشراف واحد لكل دراسة، والكود فريد داخل فرع الإشراف
                e.HasIndex(x => x.StudyProjectId).IsUnique().HasFilter("[StudyProjectId] IS NOT NULL");
                e.HasIndex(x => new { x.BranchId, x.Code }).IsUnique();
                e.HasIndex(x => new { x.BranchId, x.Status, x.CreatedAt });
                e.HasIndex(x => new { x.BranchId, x.SiteId });
            });

            builder.Entity<SupervisionBoq>(e =>
            {
                e.Property(x => x.Currency).HasConversion<int>();
                e.Property(x => x.SourceFileName).HasMaxLength(200);
                e.HasOne(x => x.Project).WithMany(p => p.Boqs).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.ImportedBy).WithMany().HasForeignKey(x => x.ImportedByUserId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.ProjectId, x.VersionNumber }).IsUnique();
                // نسخة واحدة معمول بها لكل مشروع
                e.HasIndex(x => x.ProjectId, "IX_SupervisionBoqs_Current").IsUnique().HasFilter("[IsCurrent] = 1");
            });

            builder.Entity<SupervisionBoqItem>(e =>
            {
                e.Property(x => x.Code).HasMaxLength(50).IsRequired();
                e.Property(x => x.Section).HasMaxLength(150);
                e.Property(x => x.Description).HasMaxLength(2000).IsRequired();
                e.Property(x => x.Unit).HasMaxLength(30).IsRequired();
                e.Property(x => x.Quantity).HasPrecision(18, 3);
                e.Property(x => x.EstimatedUnitPrice).HasPrecision(18, 2);
                e.HasOne(x => x.Boq).WithMany(b => b.Items).HasForeignKey(x => x.BoqId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => new { x.BoqId, x.SortOrder });
                e.HasIndex(x => new { x.BoqId, x.Code });
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionBoqItems_Values",
                    "[Quantity] >= 0 AND ([EstimatedUnitPrice] IS NULL OR [EstimatedUnitPrice] >= 0)"));
            });

            // ==================== العقد وبنوده وكفالاته ====================
            builder.Entity<SupervisionContract>(e =>
            {
                e.Property(x => x.Number).HasMaxLength(50);
                e.Property(x => x.Title).HasMaxLength(200).IsRequired();
                e.Property(x => x.Scope).HasMaxLength(2000);
                e.Property(x => x.Status).HasConversion<int>();
                e.Property(x => x.Currency).HasConversion<int>();
                e.Property(x => x.UsdToSypRate).HasPrecision(18, 6);
                e.Property(x => x.Value).HasPrecision(18, 2);
                e.Property(x => x.ChangesValue).HasPrecision(18, 2);
                e.Property(x => x.ChangeIncreases).HasPrecision(18, 2);
                e.Property(x => x.ChangeDecreases).HasPrecision(18, 2);
                e.Property(x => x.ContractDate).HasColumnType("date");
                e.Property(x => x.CertifiedDate).HasColumnType("date");
                e.Property(x => x.CommencementDate).HasColumnType("date");
                e.Property(x => x.ActualEndDate).HasColumnType("date");
                e.Property(x => x.WarrantyStart).HasColumnType("date");
                e.Property(x => x.WarrantyEnd).HasColumnType("date");
                Terms(e);
                e.Property(x => x.PaymentTerms).HasMaxLength(1000);
                e.Property(x => x.ClosingReason).HasMaxLength(1000);
                e.Property(x => x.RowVersion).IsRowVersion();
                e.HasOne(x => x.Project).WithMany(p => p.Contracts).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Contractor).WithMany().HasForeignKey(x => x.ContractorId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Tender).WithMany().HasForeignKey(x => x.TenderId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => x.Number).IsUnique().HasFilter("[Number] IS NOT NULL");
                // عقد واحد سارٍ لكل عملية تعاقد (9 = ملغى: يُرسى على الاحتياط بعده)
                e.HasIndex(x => x.TenderId).IsUnique().HasFilter("[TenderId] IS NOT NULL AND [Status] <> 9");
                e.HasIndex(x => new { x.ProjectId, x.Status });
                e.HasIndex(x => x.ContractorId);
                e.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_SupervisionContracts_Percents", Percents);
                    t.HasCheckConstraint("CK_SupervisionContracts_Values",
                        "[Value] >= 0 AND [DurationDays] > 0 AND [WarrantyMonths] >= 0 AND ([UsdToSypRate] IS NULL OR [UsdToSypRate] > 0)");
                    // أوامر التغيير لا تُنزل القيمة تحت الصفر ولا المدة إلى صفر
                    t.HasCheckConstraint("CK_SupervisionContracts_Changes",
                        "[Value] + [ChangesValue] >= 0 AND [DurationDays] + [ExtensionDays] > 0 AND [JustifiedDays] >= 0 " +
                        "AND [ChangeIncreases] >= 0 AND [ChangeDecreases] >= 0");
                    // المفسوخ والملغى بسبب دائماً
                    t.HasCheckConstraint("CK_SupervisionContracts_Closing", "[Status] NOT IN (8, 9) OR [ClosingReason] IS NOT NULL");
                });
            });

            builder.Entity<SupervisionContractItem>(e =>
            {
                e.Property(x => x.Code).HasMaxLength(50).IsRequired();
                e.Property(x => x.Description).HasMaxLength(2000).IsRequired();
                e.Property(x => x.Unit).HasMaxLength(30).IsRequired();
                e.Property(x => x.Quantity).HasPrecision(18, 3);
                e.Property(x => x.QuantityChange).HasPrecision(18, 3);
                e.Property(x => x.UnitPrice).HasPrecision(18, 2);
                e.HasOne(x => x.Contract).WithMany(c => c.Items).HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.BoqItem).WithMany().HasForeignKey(x => x.BoqItemId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.ContractId, x.SortOrder });
                // بند جدول الكميات مرة واحدة في العقد
                e.HasIndex(x => new { x.ContractId, x.BoqItemId }).IsUnique().HasFilter("[BoqItemId] IS NOT NULL");
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionContractItems_Values",
                    "[Quantity] >= 0 AND [UnitPrice] >= 0 AND [Quantity] + [QuantityChange] >= 0"));
            });

            builder.Entity<SupervisionGuarantee>(e =>
            {
                e.Property(x => x.Kind).HasConversion<int>();
                e.Property(x => x.Form).HasConversion<int>();
                e.Property(x => x.Status).HasConversion<int>();
                e.Property(x => x.Currency).HasConversion<int>();
                e.Property(x => x.Number).HasMaxLength(50);
                e.Property(x => x.BankName).HasMaxLength(150);
                e.Property(x => x.Amount).HasPrecision(18, 2);
                e.Property(x => x.IssueDate).HasColumnType("date");
                e.Property(x => x.ExpiryDate).HasColumnType("date");
                e.Property(x => x.DecisionDate).HasColumnType("date");
                e.Property(x => x.DecisionReason).HasMaxLength(500);
                e.Property(x => x.RowVersion).IsRowVersion();
                e.HasOne(x => x.Contract).WithMany(c => c.Guarantees).HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Bid).WithMany(b => b.Guarantees).HasForeignKey(x => x.BidId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.DecidedBy).WithMany().HasForeignKey(x => x.DecidedByUserId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
                // تنبيه الانتهاء يبحث في المحجوز منها بترتيب الانتهاء
                e.HasIndex(x => new { x.Status, x.ExpiryDate });
                e.ToTable(t =>
                {
                    // تأمين العرض أولي (1) دائماً
                    t.HasCheckConstraint("CK_SupervisionGuarantees_OneOwner", ExactlyOne("ContractId", "BidId") + " AND ([BidId] IS NULL OR [Kind] = 1)");
                    t.HasCheckConstraint("CK_SupervisionGuarantees_Amount", "[Amount] >= 0");
                    t.HasCheckConstraint("CK_SupervisionGuarantees_Decision", "[Status] = 1 OR [DecisionDate] IS NOT NULL");
                });
            });

            Documents(builder);
            Visits(builder);
            Quantities(builder);
            Acceptances(builder);
            Contracting(builder);
            Changes(builder);

            // ==================== المرفقات وسجل النشاط ====================
            builder.Entity<SupervisionAttachment>(e =>
            {
                e.Property(x => x.Kind).HasConversion<int>();
                e.Property(x => x.Caption).HasMaxLength(300);
                e.Property(x => x.FileName).HasMaxLength(200).IsRequired();
                e.Property(x => x.ContentType).HasMaxLength(150).IsRequired();
                e.Property(x => x.StorageKey).HasMaxLength(80).IsRequired();
                e.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Contract).WithMany().HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Contractor).WithMany().HasForeignKey(x => x.ContractorId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Guarantee).WithMany().HasForeignKey(x => x.GuaranteeId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Document).WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Tender).WithMany().HasForeignKey(x => x.TenderId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Bid).WithMany().HasForeignKey(x => x.BidId).OnDelete(DeleteBehavior.Cascade);
                // حذف ملاحظة يُبقي صورتها في زيارتها بلا ربط
                e.HasOne(x => x.Finding).WithMany().HasForeignKey(x => x.FindingId).OnDelete(DeleteBehavior.SetNull);
                e.HasOne(x => x.UploadedBy).WithMany().HasForeignKey(x => x.UploadedByUserId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => x.StorageKey).IsUnique();
                e.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_SupervisionAttachments_OneOwner",
                        ExactlyOne("ProjectId", "ContractId", "ContractorId", "GuaranteeId", "DocumentId", "TenderId", "BidId"));
                    t.HasCheckConstraint("CK_SupervisionAttachments_Finding", "[FindingId] IS NULL OR [DocumentId] IS NOT NULL");
                });
            });

            builder.Entity<SupervisionActivityLog>(e =>
            {
                e.Property(x => x.EntityType).HasConversion<int>();
                e.Property(x => x.Action).HasConversion<int>();
                e.Property(x => x.Title).HasMaxLength(200).IsRequired();
                e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.ProjectId, x.CreatedAt });
                e.HasIndex(x => new { x.EntityType, x.EntityId });
            });
        }

        // ==================== الوثائق: الرأس ومن عليها ====================
        private static void Documents(ModelBuilder builder)
        {
            builder.Entity<SupervisionNumberSequence>(e =>
            {
                e.HasKey(x => new { x.DocumentKind, x.Year });
                e.Property(x => x.DocumentKind).HasConversion<int>();
            });

            builder.Entity<SupervisionDocument>(e =>
            {
                e.Property(x => x.Kind).HasConversion<int>();
                e.Property(x => x.Source).HasConversion<int>();
                e.Property(x => x.Status).HasConversion<int>();
                e.Property(x => x.Number).HasMaxLength(30).IsRequired();
                e.Property(x => x.PaperNumber).HasMaxLength(50);
                e.Property(x => x.DocumentDate).HasColumnType("date");
                e.Property(x => x.EffectiveDate).HasColumnType("date");
                e.Property(x => x.SiteHandoverDate).HasColumnType("date");
                e.Property(x => x.ValidUntil).HasColumnType("date");
                e.Property(x => x.StatusReason).HasMaxLength(1000);
                e.Property(x => x.Summary).HasMaxLength(2000);
                e.Property(x => x.RowVersion).IsRowVersion();
                e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Contract).WithMany().HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Tender).WithMany().HasForeignKey(x => x.TenderId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.NoticeOf).WithMany().HasForeignKey(x => x.AwardDocumentId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.AnnexOf).WithMany().HasForeignKey(x => x.ChangeDocumentId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => x.Number).IsUnique();
                e.HasIndex(x => new { x.BranchId, x.Kind, x.DocumentDate });
                e.HasIndex(x => new { x.ProjectId, x.Kind, x.DocumentDate });
                e.HasIndex(x => new { x.ContractId, x.Kind, x.DocumentDate });
                // وثيقة واحدة معمول بها لكل عقد: أمر المباشرة وكتاب الانتهاء ومحضرا الاستلام (3 = مؤرشفة). محضر استلام
                // «مرفوض» يُؤرشف بلا تاريخ مؤثر، فلا يمنع محضراً بعده
                e.HasIndex(x => new { x.ContractId, x.Kind }, "IX_SupervisionDocuments_Milestone").IsUnique()
                    .HasFilter("[Status] = 3 AND [Kind] IN (3, 8, 45, 48) AND [EffectiveDate] IS NOT NULL");
                // الغرامة عن تأخير العقد كله، فكتاب واحد لكل عقد
                e.HasIndex(x => x.ContractId, "IX_SupervisionDocuments_Penalty").IsUnique().HasFilter("[Kind] = 23");
                // ملحق واحد لكل أمر تغيير
                e.HasIndex(x => x.ChangeDocumentId, "IX_SupervisionDocuments_Annex").IsUnique().HasFilter("[ChangeDocumentId] IS NOT NULL");
                e.ToTable(t =>
                {
                    // لجنة التنفيذ واستلام الموقع والأرشيف قد تخص المشروع كله، ووثائق التعاقد (60–64) تسبق العقد؛ والباقي يخص عقداً
                    t.HasCheckConstraint("CK_SupervisionDocuments_Contract", "[Kind] IN (1, 2, 9, 10, 11, 12, 60, 61, 62, 63, 64) OR [ContractId] IS NOT NULL");
                    // قرارا لجنتي الفض لكل عمليات الفرع؛ والمحضر وكتاب الترسية وإخطارها لعملية
                    t.HasCheckConstraint("CK_SupervisionDocuments_Owner",
                        "([Kind] IN (60, 61) OR [ProjectId] IS NOT NULL) AND ([Kind] NOT IN (62, 63, 64) OR [TenderId] IS NOT NULL) " +
                        "AND ([Kind] NOT IN (60, 61, 64) OR [ValidUntil] IS NOT NULL) AND ([Kind] = 64 OR [AwardDocumentId] IS NULL)");
                    // ملحق العقد (21) يصدر عن أمر تغيير، ولا يشير إليه غيره
                    t.HasCheckConstraint("CK_SupervisionDocuments_Annex",
                        "([Kind] = 21 AND [ChangeDocumentId] IS NOT NULL) OR ([Kind] <> 21 AND [ChangeDocumentId] IS NULL)");
                    t.HasCheckConstraint("CK_SupervisionDocuments_Effective", "[Status] <> 3 OR [Kind] NOT IN (3, 8) OR [EffectiveDate] IS NOT NULL");
                    // المرفوضة (4) والملغاة (5) بسبب دائماً
                    t.HasCheckConstraint("CK_SupervisionDocuments_Reason", "[Status] NOT IN (4, 5) OR [StatusReason] IS NOT NULL");
                });
            });

            builder.Entity<SupervisionApproval>(e =>
            {
                e.Property(x => x.Kind).HasConversion<int>();
                e.Property(x => x.PersonName).HasMaxLength(150);
                e.Property(x => x.Title).HasMaxLength(150);
                e.Property(x => x.Role).HasConversion<int>();
                e.Property(x => x.Decision).HasConversion<int>();
                e.Property(x => x.Note).HasMaxLength(2000);
                e.Property(x => x.DeductionAmount).HasPrecision(18, 2);
                e.HasOne(x => x.Document).WithMany(d => d.Approvals).HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Signature).WithMany().HasForeignKey(x => x.SignatureId).OnDelete(DeleteBehavior.Restrict);
                // صريح لأن EF يعدّ الفهارس المصفّاة أدناه بديلاً عنه، ولا تصلح لقراءة كل أسماء الوثيقة
                e.HasIndex(x => x.DocumentId);
                // المنصب يوقّع الوثيقة مرة واحدة، والعضو كذلك
                e.HasIndex(x => new { x.DocumentId, x.Role }).IsUnique().HasFilter("[Role] IS NOT NULL");
                e.HasIndex(x => new { x.DocumentId, x.UserId }).IsUnique().HasFilter("[Kind] = 2");
                // «بانتظار توقيعي» (1 = بانتظار)
                e.HasIndex(x => x.DocumentId, "IX_SupervisionApprovals_Pending").HasFilter("[Decision] = 1");
                e.ToTable(t =>
                {
                    // 1 بالمنصب: يوقّعه من يملك صلاحيته فاسمه فارغ حتى يوقّع. 2 بالعضوية: العضو معروف. 3 اسم على الورق: موظف أو
                    // اسم كما كُتب، ولا يُربط بتوقيع إلكتروني
                    t.HasCheckConstraint("CK_SupervisionApprovals_Kind",
                        "([Kind] = 1 AND [Role] IS NOT NULL AND [PersonName] IS NULL AND [Decision] IS NOT NULL) " +
                        "OR ([Kind] = 2 AND [Role] IS NULL AND [UserId] IS NOT NULL AND [PersonName] IS NULL AND [Decision] IS NOT NULL) " +
                        "OR ([Kind] = 3 AND [Role] IS NULL AND [Decision] IS NULL AND [SignatureId] IS NULL AND " + ExactlyOne("UserId", "PersonName") + ")");
                    // لا قرار (2–4) بلا صاحبه ووقته، ولا رفض (4) بلا سببه
                    t.HasCheckConstraint("CK_SupervisionApprovals_Decision",
                        "([Decision] IS NULL OR [Decision] = 1 OR ([UserId] IS NOT NULL AND [DecidedAt] IS NOT NULL)) " +
                        "AND ([Decision] IS NULL OR [Decision] <> 4 OR [Note] IS NOT NULL) AND ([DeductionAmount] IS NULL OR [DeductionAmount] >= 0)");
                });
            });

            builder.Entity<SupervisionCommitteeMember>(e =>
            {
                e.Property(x => x.PersonName).HasMaxLength(150);
                e.Property(x => x.Role).HasConversion<int>();
                e.Property(x => x.JobTitle).HasMaxLength(150);
                e.HasOne(x => x.Document).WithMany(d => d.Members).HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionCommitteeMembers_OnePerson", ExactlyOne("UserId", "PersonName")));
            });
        }

        // ==================== الزيارات والملاحظات ====================
        private static void Visits(ModelBuilder builder)
        {
            builder.Entity<SupervisionVisit>(e =>
            {
                e.HasKey(x => x.DocumentId);
                e.Property(x => x.DocumentId).ValueGeneratedNever();
                e.Property(x => x.VisitType).HasConversion<int>();
                e.Property(x => x.ContractorRepresentative).HasMaxLength(150);
                e.Property(x => x.SiteEngineer).HasMaxLength(150);
                e.Property(x => x.WorksInProgress).HasMaxLength(4000);
                e.Property(x => x.WorkProgressPercent).HasPrecision(5, 2);
                e.Property(x => x.Recommendations).HasMaxLength(4000);
                e.Property(x => x.ReferredTo).HasMaxLength(200);
                e.Property(x => x.NextVisitDate).HasColumnType("date");
                e.Property(x => x.CheckedReferences).HasConversion<int>();
                e.HasOne(x => x.Document).WithOne(d => d.Visit).HasForeignKey<SupervisionVisit>(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.EnteredBy).WithMany().HasForeignKey(x => x.EnteredByUserId).OnDelete(DeleteBehavior.Restrict);
                // التنبيه الدوري: زيارات لم تُدخل نتائجها، ومواعيد الزيارات التالية
                e.HasIndex(x => x.PlannedAt).HasFilter("[EnteredAt] IS NULL AND [EntryReminderAt] IS NULL");
                e.HasIndex(x => x.NextVisitDate).HasFilter("[NextVisitDate] IS NOT NULL AND [NextVisitReminderAt] IS NULL");
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionVisits_Results",
                    "([EnteredAt] IS NULL OR ([VisitedAt] IS NOT NULL AND [EnteredByUserId] IS NOT NULL)) " +
                    "AND ([WorkProgressPercent] IS NULL OR [WorkProgressPercent] BETWEEN 0 AND 100)"));
            });

            builder.Entity<SupervisionVisitCheck>(e =>
            {
                e.Property(x => x.Subject).HasMaxLength(500).IsRequired();
                e.Property(x => x.Reference).HasMaxLength(300);
                e.Property(x => x.Result).HasConversion<int>();
                e.HasOne(x => x.Visit).WithMany(v => v.Checks).HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.ContractItem).WithMany().HasForeignKey(x => x.ContractItemId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Finding).WithMany().HasForeignKey(x => x.FindingId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<SupervisionFinding>(e =>
            {
                e.Property(x => x.Description).HasMaxLength(1000).IsRequired();
                e.Property(x => x.Location).HasMaxLength(300);
                e.Property(x => x.Priority).HasConversion<int>();
                e.Property(x => x.CorrectiveAction).HasMaxLength(1000);
                e.Property(x => x.ResponsibleParty).HasMaxLength(200);
                e.Property(x => x.FirstDueDate).HasColumnType("date");
                e.Property(x => x.DueDate).HasColumnType("date");
                e.Property(x => x.Status).HasConversion<int>();
                e.Property(x => x.RowVersion).IsRowVersion();
                e.HasOne(x => x.Contract).WithMany().HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.OpenedIn).WithMany().HasForeignKey(x => x.OpenedInDocumentId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.ClosedIn).WithMany().HasForeignKey(x => x.ClosedInDocumentId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.ContractItem).WithMany().HasForeignKey(x => x.ContractItemId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.ContractId, x.RefNumber }).IsUnique();
                e.HasIndex(x => new { x.ContractId, x.Status, x.DueDate });
                // التنبيه الدوري: المفتوح الذي فات موعده ولم يُنبَّه عنه (1 = مفتوحة)
                e.HasIndex(x => x.DueDate).HasFilter("[Status] = 1 AND [DueDate] IS NOT NULL AND [OverdueNotifiedAt] IS NULL");
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionFindings_Closed", "[Status] <> 2 OR [ClosedInDocumentId] IS NOT NULL"));
            });

            builder.Entity<SupervisionFindingFollowUp>(e =>
            {
                e.Property(x => x.Treatment).HasMaxLength(1000);
                e.Property(x => x.Evidence).HasMaxLength(500);
                e.Property(x => x.Result).HasConversion<int>();
                e.Property(x => x.DueDate).HasColumnType("date");
                e.HasOne(x => x.Finding).WithMany(f => f.FollowUps).HasForeignKey(x => x.FindingId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Document).WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.FindingId, x.DocumentId }).IsUnique();
                // لا تُغلق ملاحظة بلا دليل (1 = مغلقة)
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionFindingFollowUps_Evidence", "[Result] <> 1 OR [Evidence] IS NOT NULL"));
            });
        }

        // ==================== حصر الكميات ومطابقة المواد ====================
        private static void Quantities(ModelBuilder builder)
        {
            builder.Entity<SupervisionQuantityReport>(e =>
            {
                e.HasKey(x => x.DocumentId);
                e.Property(x => x.DocumentId).ValueGeneratedNever();
                e.Property(x => x.PeriodFrom).HasColumnType("date");
                e.Property(x => x.PeriodTo).HasColumnType("date");
                e.Property(x => x.ProgressPercent).HasPrecision(5, 2);
                e.Property(x => x.MeasuredPercent).HasPrecision(5, 2);
                e.Property(x => x.ExecutedValue).HasPrecision(18, 2);
                e.HasOne(x => x.Document).WithOne(d => d.QuantityReport).HasForeignKey<SupervisionQuantityReport>(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionQuantityReports_Values",
                    "[PeriodTo] >= [PeriodFrom] AND ([ProgressPercent] IS NULL OR [ProgressPercent] BETWEEN 0 AND 100) " +
                    "AND ([MeasuredPercent] IS NULL OR [MeasuredPercent] BETWEEN 0 AND 100)"));
            });

            builder.Entity<SupervisionQuantityLine>(e =>
            {
                e.Property(x => x.ExecutionQuantity).HasPrecision(18, 3);
                e.Property(x => x.SupervisionQuantity).HasPrecision(18, 3);
                e.Property(x => x.SurveyQuantity).HasPrecision(18, 3);
                e.Property(x => x.ContractorQuantity).HasPrecision(18, 3);
                e.Property(x => x.Note).HasMaxLength(500);
                e.HasOne(x => x.Report).WithMany(r => r.Lines).HasForeignKey(x => x.ReportId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.ContractItem).WithMany().HasForeignKey(x => x.ContractItemId).OnDelete(DeleteBehavior.Restrict);
                // البند مرة واحدة في المحضر
                e.HasIndex(x => new { x.ReportId, x.ContractItemId }).IsUnique();
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionQuantityLines_Values",
                    "([ExecutionQuantity] IS NOT NULL OR [SupervisionQuantity] IS NOT NULL OR [ContractorQuantity] IS NOT NULL OR [SurveyQuantity] IS NOT NULL) " +
                    "AND ([ExecutionQuantity] IS NULL OR [ExecutionQuantity] >= 0) AND ([SupervisionQuantity] IS NULL OR [SupervisionQuantity] >= 0) " +
                    "AND ([ContractorQuantity] IS NULL OR [ContractorQuantity] >= 0) AND ([SurveyQuantity] IS NULL OR [SurveyQuantity] >= 0)"));
            });

            builder.Entity<SupervisionMaterialReport>(e =>
            {
                e.HasKey(x => x.DocumentId);
                e.Property(x => x.DocumentId).ValueGeneratedNever();
                e.Property(x => x.WarehouseName).HasMaxLength(150);
                e.Property(x => x.ReceivedByName).HasMaxLength(150);
                e.Property(x => x.ReceivedDate).HasColumnType("date");
                e.Property(x => x.WithdrawalReportNumber).HasMaxLength(50);
                e.Property(x => x.WithdrawalReportDate).HasColumnType("date");
                e.Property(x => x.ControlReportNumber).HasMaxLength(50);
                e.Property(x => x.ControlReportDate).HasColumnType("date");
                e.HasOne(x => x.Document).WithOne(d => d.MaterialReport).HasForeignKey<SupervisionMaterialReport>(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.QuantityReport).WithMany().HasForeignKey(x => x.QuantityReportId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<SupervisionMaterialLine>(e =>
            {
                e.Property(x => x.MaterialCode).HasMaxLength(50);
                e.Property(x => x.Material).HasMaxLength(300).IsRequired();
                e.Property(x => x.Unit).HasMaxLength(30).IsRequired();
                e.Property(x => x.WithdrawnQuantity).HasPrecision(18, 3);
                e.Property(x => x.ExecutedQuantity).HasPrecision(18, 3);
                e.Property(x => x.ReturnedQuantity).HasPrecision(18, 3);
                e.Property(x => x.UnitPrice).HasPrecision(18, 2);
                e.Property(x => x.ProposedAction).HasMaxLength(300);
                e.HasOne(x => x.Report).WithMany(r => r.Lines).HasForeignKey(x => x.ReportId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => new { x.ReportId, x.SortOrder });
                e.ToTable(t => t.HasCheckConstraint("CK_SupervisionMaterialLines_Values",
                    "[WithdrawnQuantity] >= 0 AND [ExecutedQuantity] >= 0 AND [ReturnedQuantity] >= 0 AND ([UnitPrice] IS NULL OR [UnitPrice] >= 0)"));
            });
        }

        /// <summary>دقة الشروط المالية واحدة في الإعدادات والعقد (ISupervisionTerms)</summary>
        private static void Terms<T>(EntityTypeBuilder<T> e) where T : class, ISupervisionTerms
        {
            e.Property(x => x.DailyPenaltyPercent).HasPrecision(7, 4);
            e.Property(x => x.PenaltyCapPercent).HasPrecision(5, 2);
            e.Property(x => x.FinalGuaranteePercent).HasPrecision(5, 2);
            e.Property(x => x.RetentionPercent).HasPrecision(5, 2);
            e.Property(x => x.ChangeLimitPercent).HasPrecision(5, 2);
        }
    }
}
