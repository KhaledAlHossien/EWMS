using Domain.Entities.AssignedTasks;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.DeviceInventory;
using Domain.Entities.EngineeringSupervision;
using Domain.Entities.Identity;
using Domain.Entities.Maintenance;
using Domain.Entities.MapLayers;
using Domain.Entities.Notifications;
using Domain.Entities.Organization;
using Domain.Entities.Reports;
using Domain.Entities.SystemSettings;
using Domain.Entities.ToDoLists;
using Domain.Entities.Vacations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Infrastructure.Persistence.Data
{
    public class DataContext : DbContext
    {
        private readonly DataChangeCollector? _changes;

        public DataContext(DbContextOptions<DataContext> options, DataChangeCollector? changes = null) : base(options)
        {
            _changes = changes;
        }

        // ==================== البث اللحظي «تغيّرت البيانات» ====================
        // قبل الحفظ (بعده تصبح السجلات Unchanged وتفقد المحذوفة قيمها): مجال كل سجل مضاف/معدّل/محذوف ومفاتيح ما يخصه
        // (DataChangeKeys). بعد نجاح الحفظ: مفاتيح المضافة (أرقامها تولد بالحفظ)، ثم تُسلَّم لـ DataChangeCollector الذي
        // يبثّها مرة واحدة عند نهاية الطلب. بلا جامع (الاختبارات وأداة الترحيل) لا شيء يتغيّر.
        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            var pending = CollectChangesAsync(sync: true).AsTask().GetAwaiter().GetResult();
            var result = base.SaveChanges(acceptAllChangesOnSuccess);
            RecordAsync(pending, sync: true).AsTask().GetAwaiter().GetResult();
            return result;
        }

        public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            var pending = await CollectChangesAsync(sync: false, cancellationToken);
            var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            // بعد الحفظ لا شيء يرمي، ولا حتى الإلغاء: البيانات حُفظت
            await RecordAsync(pending, sync: false, CancellationToken.None);
            return result;
        }

        /// <summary>دفعة أكبر من هذا (استيراد Excel…) تُبث بمجالاتها بلا مفاتيح: كل صفحة في المجال تعيد التحميل</summary>
        private const int MaxKeyedEntries = 200;

        private sealed class PendingChanges
        {
            public HashSet<string> Topics { get; } = [];
            public HashSet<string>? Keys { get; set; } = [];
            public List<(EntityEntry Entry, string Topic)> Added { get; } = [];
        }

        private async ValueTask<PendingChanges?> CollectChangesAsync(bool sync, CancellationToken cancellationToken = default)
        {
            if (_changes == null) return null;
            if (ChangeTracker.AutoDetectChangesEnabled) ChangeTracker.DetectChanges();
            var changed = ChangeTracker.Entries()
                .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                .Select(e => (Entry: e, Topic: DataChangeTopics.Of(e)))
                .Where(x => x.Topic != null)
                .ToList();   // نسخة: Find أثناء الصعود يضيف سجلات إلى المتتبّع
            if (changed.Count == 0) return null;

            var pending = new PendingChanges();
            if (changed.Count > MaxKeyedEntries) pending.Keys = null;
            var find = Finder(sync, cancellationToken);
            foreach (var (entry, topic) in changed)
            {
                pending.Topics.Add(topic!);
                if (pending.Keys == null) continue;
                // المضاف: أرقامه وأرقام ما يشير إليه من سجلات جديدة مؤقتة قبل الحفظ — مفاتيحه بعده
                if (entry.State == EntityState.Added) { pending.Added.Add((entry, topic!)); continue; }
                if (!await TryAddKeysAsync(entry, topic!, pending.Keys, find)) pending.Keys = null;
            }
            return pending;
        }

        private async ValueTask RecordAsync(PendingChanges? pending, bool sync, CancellationToken cancellationToken = default)
        {
            if (pending == null) return;
            if (pending.Keys != null)
            {
                var find = Finder(sync, cancellationToken);
                foreach (var (entry, topic) in pending.Added)
                    if (!await TryAddKeysAsync(entry, topic, pending.Keys, find)) { pending.Keys = null; break; }
            }
            _changes!.Add(pending.Topics, pending.Keys);
        }

        /// <summary>
        /// المفاتيح وسيلة تحسين فقط: أي خطأ في حسابها لا يمسّ الحفظ (ولا يرمي بعده)، والبث يجري بلا مفاتيح —
        /// فتعيد كل صفحة في المجال التحميل كما لو لم تكن.
        /// </summary>
        private async ValueTask<bool> TryAddKeysAsync(EntityEntry entry, string topic, HashSet<string> keys, Func<Type, object, ValueTask<object?>> find)
        {
            try
            {
                if (DataChangeKeys.OwnKey(entry) is { } own) keys.Add(own);
                await DataChangeKeys.AddRelatedAsync(this, entry, topic, keys, find);
                return true;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception) { return false; }
        }

        private Func<Type, object, ValueTask<object?>> Finder(bool sync, CancellationToken cancellationToken) => sync
            ? (type, key) => ValueTask.FromResult(Find(type, key))
            : (type, key) => FindAsync(type, [key], cancellationToken);

        // ==================== DbSets ====================
        public DbSet<Branch> Branches { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<Office> Offices { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<Vacation> Vacation { get; set; }
        public DbSet<VacationType> VacationType { get; set; }
        public DbSet<VacationSegment> VacationSegments { get; set; }
        public DbSet<PublicHoliday> PublicHolidays { get; set; }
        public DbSet<WelcomeMessage> WelcomeMessages { get; set; }
        public DbSet<Domain.Entities.SystemSettings.WorkdaySettings> WorkdaySettings { get; set; }
        public DbSet<VacationAttachment> VacationAttachments { get; set; }
        public DbSet<VacationAttachmentContent> VacationAttachmentContents { get; set; }
        public DbSet<UserToken> UserTokens { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Site> Sites { get; set; }
        public DbSet<Device> Devices { get; set; }
        public DbSet<DeviceSite> DeviceSites { get; set; }
        // طبقات خرائط الفروع (1.2.0)
        public DbSet<MapLayer> MapLayers { get; set; }
        public DbSet<MapLayerField> MapLayerFields { get; set; }
        public DbSet<MapEntry> MapEntries { get; set; }
        public DbSet<MapEntryFile> MapEntryFiles { get; set; }
        public DbSet<MapEntryFileContent> MapEntryFileContents { get; set; }
        public DbSet<DeviceInventoryLog> DeviceInventoryLogs { get; set; }
        public DbSet<ReportExportLog> ReportExportLogs { get; set; }
        public DbSet<AssignedTask> AssignedTasks { get; set; }
        public DbSet<AssignedTaskActivity> AssignedTaskActivities { get; set; }
        public DbSet<AssignedTaskAttachment> AssignedTaskAttachments { get; set; }
        public DbSet<AssignedTaskAttachmentContent> AssignedTaskAttachmentContents { get; set; }
        public DbSet<AssignedTaskChecklistItem> AssignedTaskChecklistItems { get; set; }
        public DbSet<AssignedTaskTemplate> AssignedTaskTemplates { get; set; }
        public DbSet<AssignedTaskTemplateItem> AssignedTaskTemplateItems { get; set; }
        public DbSet<AssignedTaskRecurrence> AssignedTaskRecurrences { get; set; }
        public DbSet<AssignedTaskLink> AssignedTaskLinks { get; set; }
        public DbSet<DeviceType> DeviceTypes { get; set; }
        public DbSet<DeviceCompany> DeviceCompanies { get; set; }
        public DbSet<DamageType> DamageTypes { get; set; }
        public DbSet<MaintenanceRequestStatus> MaintenanceRequestStatuses { get; set; }
        public DbSet<DeviceMaintenance> DeviceMaintenances { get; set; }
        public DbSet<MaintenanceRequest> MaintenanceRequests { get; set; }
        public DbSet<MaintenanceTask> MaintenanceTasks { get; set; }
        public DbSet<MaintenanceRequestActivity> MaintenanceRequestActivities { get; set; }
        public DbSet<MaintenanceTransferRequest> MaintenanceTransferRequests { get; set; }
        public DbSet<SparePart> SpareParts { get; set; }
        public DbSet<SparePartDeviceType> SparePartDeviceTypes { get; set; }
        public DbSet<SparePartDeviceCompany> SparePartDeviceCompanies { get; set; }
        public DbSet<SparePartMovement> SparePartMovements { get; set; }
        public DbSet<MaintenanceRequestPart> MaintenanceRequestParts { get; set; }
        public DbSet<UserSignature> UserSignatures { get; set; }
        public DbSet<ToDoList> ToDoLists { get; set; }
        public DbSet<ToDoItem> ToDoItems { get; set; }

        // ==================== فرع الدراسات المركزية (التكوين في CentralStudiesModel) ====================
        public DbSet<StudyBranch> StudyBranches { get; set; }
        public DbSet<StudyAttachmentType> StudyAttachmentTypes { get; set; }
        public DbSet<StudyBeneficiary> StudyBeneficiaries { get; set; }
        public DbSet<StudySubBeneficiary> StudySubBeneficiaries { get; set; }
        public DbSet<EngineeringDiscipline> EngineeringDisciplines { get; set; }
        public DbSet<StudyRequest> StudyRequests { get; set; }
        public DbSet<StudyAssignment> StudyAssignments { get; set; }
        public DbSet<StudyAssignmentResponse> StudyAssignmentResponses { get; set; }
        public DbSet<ResponseBuilding> ResponseBuildings { get; set; }
        public DbSet<ResponseCostItem> ResponseCostItems { get; set; }
        public DbSet<ResponseStaffEstimate> ResponseStaffEstimates { get; set; }
        public DbSet<ResponseLogisticItem> ResponseLogisticItems { get; set; }
        public DbSet<StudyStartOrder> StudyStartOrders { get; set; }
        public DbSet<StartOrderStaff> StartOrderStaff { get; set; }
        public DbSet<StartOrderResource> StartOrderResources { get; set; }
        public DbSet<StudyProject> StudyProjects { get; set; }
        public DbSet<ProjectDepartment> ProjectDepartments { get; set; }
        public DbSet<ProjectMember> ProjectMembers { get; set; }
        public DbSet<ProjectStage> ProjectStages { get; set; }
        public DbSet<StageTask> StageTasks { get; set; }
        public DbSet<ProjectDrawing> ProjectDrawings { get; set; }
        public DbSet<ArchitecturalVersion> ArchitecturalVersions { get; set; }
        public DbSet<DesignApproval> DesignApprovals { get; set; }
        public DbSet<StudyApproval> StudyApprovals { get; set; }
        public DbSet<StudyAttachment> StudyAttachments { get; set; }
        public DbSet<StudyScheduleFile> StudyScheduleFiles { get; set; }
        public DbSet<StudyQualityReport> StudyQualityReports { get; set; }
        public DbSet<StudyProjectRevision> StudyProjectRevisions { get; set; }
        public DbSet<StudyEndDateChange> StudyEndDateChanges { get; set; }
        public DbSet<StudyActivityLog> StudyActivityLogs { get; set; }
        public DbSet<StudyNumberSequence> StudyNumberSequences { get; set; }
        public DbSet<StudyDiwanTransaction> StudyDiwanTransactions { get; set; }
        public DbSet<StudyDiwanRound> StudyDiwanRounds { get; set; }

        // ==================== فرع الإشراف الهندسي (التكوين في EngineeringSupervisionModel) ====================
        public DbSet<SupervisionSettings> SupervisionSettings { get; set; }
        public DbSet<SupervisionExecutingBranch> SupervisionExecutingBranches { get; set; }
        public DbSet<SupervisionContractor> SupervisionContractors { get; set; }
        public DbSet<SupervisionProject> SupervisionProjects { get; set; }
        public DbSet<SupervisionBoq> SupervisionBoqs { get; set; }
        public DbSet<SupervisionBoqItem> SupervisionBoqItems { get; set; }
        public DbSet<SupervisionContract> SupervisionContracts { get; set; }
        public DbSet<SupervisionContractItem> SupervisionContractItems { get; set; }
        public DbSet<SupervisionGuarantee> SupervisionGuarantees { get; set; }
        public DbSet<SupervisionNumberSequence> SupervisionNumberSequences { get; set; }
        public DbSet<SupervisionDocument> SupervisionDocuments { get; set; }
        public DbSet<SupervisionApproval> SupervisionApprovals { get; set; }
        public DbSet<SupervisionCommitteeMember> SupervisionCommitteeMembers { get; set; }
        public DbSet<SupervisionVisit> SupervisionVisits { get; set; }
        public DbSet<SupervisionVisitCheck> SupervisionVisitChecks { get; set; }
        public DbSet<SupervisionFinding> SupervisionFindings { get; set; }
        public DbSet<SupervisionFindingFollowUp> SupervisionFindingFollowUps { get; set; }
        public DbSet<SupervisionQuantityReport> SupervisionQuantityReports { get; set; }
        public DbSet<SupervisionQuantityLine> SupervisionQuantityLines { get; set; }
        public DbSet<SupervisionMaterialReport> SupervisionMaterialReports { get; set; }
        public DbSet<SupervisionMaterialLine> SupervisionMaterialLines { get; set; }
        public DbSet<SupervisionAcceptance> SupervisionAcceptances { get; set; }
        public DbSet<SupervisionInvestmentHandover> SupervisionInvestmentHandovers { get; set; }
        public DbSet<SupervisionPriceMatch> SupervisionPriceMatches { get; set; }
        public DbSet<SupervisionPriceMatchLine> SupervisionPriceMatchLines { get; set; }
        public DbSet<SupervisionContractChange> SupervisionContractChanges { get; set; }
        public DbSet<SupervisionContractChangeLine> SupervisionContractChangeLines { get; set; }
        public DbSet<SupervisionWarning> SupervisionWarnings { get; set; }
        public DbSet<SupervisionPenalty> SupervisionPenalties { get; set; }
        public DbSet<SupervisionEvaluation> SupervisionEvaluations { get; set; }
        public DbSet<SupervisionEvaluationScore> SupervisionEvaluationScores { get; set; }
        public DbSet<SupervisionEvaluationCriterion> SupervisionEvaluationCriteria { get; set; }
        public DbSet<SupervisionTender> SupervisionTenders { get; set; }
        public DbSet<SupervisionTenderItem> SupervisionTenderItems { get; set; }
        public DbSet<SupervisionTenderCriterion> SupervisionTenderCriteria { get; set; }
        public DbSet<SupervisionBid> SupervisionBids { get; set; }
        public DbSet<SupervisionBidScore> SupervisionBidScores { get; set; }
        public DbSet<SupervisionBidPrice> SupervisionBidPrices { get; set; }
        public DbSet<SupervisionTenderSession> SupervisionTenderSessions { get; set; }
        public DbSet<SupervisionTenderSessionResult> SupervisionTenderSessionResults { get; set; }
        public DbSet<SupervisionTenderAward> SupervisionTenderAwards { get; set; }
        public DbSet<SupervisionComplaint> SupervisionComplaints { get; set; }
        public DbSet<SupervisionChecklistItem> SupervisionChecklistItems { get; set; }
        public DbSet<SupervisionChecklistAnswer> SupervisionChecklistAnswers { get; set; }
        public DbSet<SupervisionAttachment> SupervisionAttachments { get; set; }
        public DbSet<SupervisionActivityLog> SupervisionActivityLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ==================== الفهارس الفريدة (Unique Indexes) ====================
            builder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // الرقم الذاتي: فريد لمن سُجّل له، والحسابات بلا رقم (NULL) لا تتعارض فيما بينها
            builder.Entity<User>()
                .Property(u => u.PersonalIdNumber)
                .HasMaxLength(20);
            builder.Entity<User>()
                .Property(u => u.PhoneNumber)
                .HasMaxLength(20);
            builder.Entity<User>()
                .HasIndex(u => u.PersonalIdNumber)
                .IsUnique()
                .HasFilter("[PersonalIdNumber] IS NOT NULL");

            builder.Entity<Role>()
                .HasIndex(r => r.Name)
                .IsUnique();

            builder.Entity<VacationType>()
               .HasIndex(u => u.Name)
               .IsUnique();

            builder.Entity<Branch>()
                .HasIndex(b => b.Name)
                .IsUnique();

            builder.Entity<Department>()
                .HasIndex(d => d.Name)
                .IsUnique();

            builder.Entity<Office>()
                .HasIndex(o => o.Name)
                .IsUnique();

            builder.Entity<RolePermission>()
                .HasIndex(rp => new { rp.RoleId, rp.PermissionId })
                .IsUnique();

            // ==================== توثيق الأجهزة ====================
            builder.Entity<Site>(entity =>
            {
                entity.Property(s => s.Name).HasMaxLength(100).IsRequired();
                entity.Property(s => s.Description).HasMaxLength(500);
                entity.Property(s => s.GovernorateCode).HasMaxLength(10);
                entity.Property(s => s.ContactName).HasMaxLength(100);
                entity.Property(s => s.ContactPhone).HasMaxLength(20);
                entity.Property(s => s.ResponsibleParty).HasMaxLength(150);
                entity.Property(s => s.RowVersion).IsRowVersion();
                entity.HasIndex(s => s.GovernorateCode);
                entity.HasIndex(s => s.Name).IsUnique();
            });

            // الجهاز في الكتالوج: الاسم + الموديل فريدان معاً
            builder.Entity<Device>(entity =>
            {
                entity.Property(d => d.Name).HasMaxLength(100).IsRequired();
                entity.Property(d => d.Model).HasMaxLength(100);
                entity.Property(d => d.Description).HasMaxLength(500);
                entity.Property(d => d.Category).HasMaxLength(50);
                entity.Property(d => d.Manufacturer).HasMaxLength(100);
                entity.Property(d => d.RowVersion).IsRowVersion();
                entity.HasIndex(d => new { d.Name, d.Model }).IsUnique();
            });

            // لا فهرس فريد على (DeviceId, SiteId): نفس الجهاز قد يُركَّب أكثر من مرة في نفس الموقع
            builder.Entity<DeviceSite>(entity =>
            {
                entity.Property(ds => ds.Ip).HasMaxLength(15);
                entity.Property(ds => ds.SubnetMask).HasMaxLength(15);
                entity.Property(ds => ds.Gateway).HasMaxLength(15);
                entity.Property(ds => ds.UserName).HasMaxLength(100);
                entity.Property(ds => ds.Pass).HasMaxLength(2000);   // مشفّرة (أطول من الأصل)
                entity.Property(ds => ds.Note).HasMaxLength(1000);
                entity.Property(ds => ds.SN).HasMaxLength(100);
                entity.Property(ds => ds.InstallLocation).HasMaxLength(300);
                entity.Property(ds => ds.MacAddress).HasMaxLength(17);
                entity.Property(ds => ds.Port).HasMaxLength(50);
                entity.Property(ds => ds.Firmware).HasMaxLength(100);
                entity.Property(ds => ds.Status).HasConversion<int>();
                entity.Property(ds => ds.RowVersion).IsRowVersion();
                // البحث بالـ IP والرقم التسلسلي، وتنبيه تكرار الـ IP داخل الموقع
                entity.HasIndex(ds => new { ds.SiteId, ds.Ip });
                entity.HasIndex(ds => ds.Ip);
                entity.HasIndex(ds => ds.SN);
                entity.HasIndex(ds => ds.Status);
                // الوحدة المالكة: حدّ العرض وخريطة الفرع. Restrict + حراسة حذف القسم/الفرع
                entity.HasOne(ds => ds.Branch).WithMany().HasForeignKey(ds => ds.BranchId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(ds => ds.Department).WithMany().HasForeignKey(ds => ds.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            });

            // ==================== طبقات خرائط الفروع (1.2.0) ====================
            builder.Entity<MapLayer>(entity =>
            {
                entity.Property(l => l.Name).HasMaxLength(100).IsRequired();
                entity.Property(l => l.Description).HasMaxLength(500);
                entity.Property(l => l.Color).HasMaxLength(7);
                entity.Property(l => l.Source).HasMaxLength(50);
                entity.Property(l => l.SourceFilter).HasMaxLength(2000);
                entity.Property(l => l.RowVersion).IsRowVersion();
                entity.HasIndex(l => new { l.BranchId, l.Name }).IsUnique();
                entity.HasOne(l => l.Branch).WithMany().HasForeignKey(l => l.BranchId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(l => l.CreatedByUser).WithMany().HasForeignKey(l => l.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasMany(l => l.Fields).WithOne(f => f.Layer).HasForeignKey(f => f.LayerId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<MapLayerField>(entity =>
            {
                entity.Property(f => f.Label).HasMaxLength(100).IsRequired();
                entity.Property(f => f.Type).HasConversion<int>();
                entity.Property(f => f.Options).HasMaxLength(4000);
                entity.Property(f => f.FileKinds).HasMaxLength(400);
            });

            builder.Entity<MapEntry>(entity =>
            {
                entity.Property(e => e.Values).IsRequired();
                entity.Property(e => e.RowVersion).IsRowVersion();
                // حذف الطبقة أو الموقع أو القسم أو الفرع أو المستخدم مرفوض ما دامت سجلات تشير إليه (حراسة برسالة في الـ handlers)
                entity.HasOne(e => e.Layer).WithMany().HasForeignKey(e => e.LayerId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Site).WithMany().HasForeignKey(e => e.SiteId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Branch).WithMany().HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.CreatedByUser).WithMany().HasForeignKey(e => e.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.UpdatedByUser).WithMany().HasForeignKey(e => e.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.LayerId, e.SiteId });
            });

            // ملفات حقول «ملفات»: تُحذف مع سجلها أو حقلها (الحذف النهائي)، والمحتوى مع بياناته
            builder.Entity<MapEntryFile>(entity =>
            {
                entity.Property(f => f.FileName).HasMaxLength(200).IsRequired();
                entity.Property(f => f.ContentType).HasMaxLength(150).IsRequired();
                entity.Property(f => f.Kind).HasMaxLength(20).IsRequired();
                entity.Property(f => f.StorageKey).HasMaxLength(80);
                entity.HasIndex(f => f.StorageKey).IsUnique().HasFilter("[StorageKey] IS NOT NULL");
                entity.HasOne(f => f.Entry).WithMany(e => e.Files).HasForeignKey(f => f.EntryId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(f => f.Field).WithMany().HasForeignKey(f => f.FieldId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(f => f.UploadedByUser).WithMany().HasForeignKey(f => f.UploadedByUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(f => f.Content).WithOne(c => c.File).HasForeignKey<MapEntryFileContent>(c => c.FileId).OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(f => new { f.EntryId, f.FieldId });
                entity.HasIndex(f => f.UploadedAt);
            });

            builder.Entity<MapEntryFileContent>(entity => entity.HasKey(c => c.FileId));

            builder.Entity<DeviceInventoryLog>(entity =>
            {
                entity.Property(l => l.EntityType).HasConversion<int>();
                entity.Property(l => l.Action).HasConversion<int>();
                entity.Property(l => l.Title).HasMaxLength(300);
                entity.Property(l => l.Details).HasMaxLength(4000);
                entity.HasOne(l => l.User).WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(l => new { l.EntityType, l.EntityId, l.CreatedAt });
                entity.HasIndex(l => new { l.UserId, l.CreatedAt });
            });

            // سجل سحب التقارير: المستخدم Restrict (يُعطَّل لا يُحذف)، والفرع لقطة بلا مفتاح أجنبي
            builder.Entity<ReportExportLog>(entity =>
            {
                entity.Property(l => l.ReportKey).HasMaxLength(50).IsRequired();
                entity.Property(l => l.ReportTitle).HasMaxLength(150).IsRequired();
                entity.Property(l => l.Filters).HasMaxLength(1000);
                entity.Property(l => l.Format).HasConversion<int>();
                entity.HasOne(l => l.User).WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(l => l.CreatedAt);
                entity.HasIndex(l => new { l.UserId, l.CreatedAt });
                entity.HasIndex(l => new { l.BranchId, l.CreatedAt });
            });

            // ==================== تكوين العلاقات ====================

            // ---------- Branch ----------
            // 1. Department -> Branch
            builder.Entity<Department>()
                .HasOne(d => d.Branch)
                .WithMany()
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            // 2. User -> Branch
            builder.Entity<User>()
                .HasOne(u => u.Branch)
                .WithMany()
                .HasForeignKey(u => u.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            // ---------- Office ----------
            // 2.1 Office -> Department
            builder.Entity<Office>()
                .HasOne(o => o.Department)
                .WithMany()
                .HasForeignKey(o => o.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // ---------- User ----------

            // 3. User -> Role
            builder.Entity<User>()
                .HasOne(u => u.Role)
                .WithMany()
                .HasForeignKey(u => u.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            // 4. User -> Department
            builder.Entity<User>()
                .HasOne(u => u.Department)
                .WithMany()
                .HasForeignKey(u => u.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // 4.1 User -> Office
            builder.Entity<User>()
                .HasOne(u => u.Office)
                .WithMany()
                .HasForeignKey(u => u.OfficeId)
                .OnDelete(DeleteBehavior.Restrict);

            // ---------- RolePermission ----------
            // 5. RolePermission -> Role
            builder.Entity<RolePermission>()
                .HasOne(rp => rp.Role)
                .WithMany()
                .HasForeignKey(rp => rp.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            // 6. RolePermission -> Permission
            builder.Entity<RolePermission>()
                .HasOne(rp => rp.Permission)
                .WithMany()
                .HasForeignKey(rp => rp.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);

            // 7. User -> UserToken
            builder.Entity<UserToken>(e =>
            {
                // بصمة الرمز لا الرمز (Application.Common.TokenHash): 64 حرفاً ست عشرياً، فريدة
                e.Property(t => t.TokenHash).HasColumnType("char(64)").IsRequired();
                e.HasIndex(t => t.TokenHash).IsUnique();
            });
            builder.Entity<UserToken>()
                .HasOne(ut => ut.User)
                .WithMany()
                .HasForeignKey(ut => ut.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // ---------- Site / Device ----------

            // 7.2 DeviceSite -> Device
            builder.Entity<DeviceSite>()
                .HasOne(ds => ds.Device)
                .WithMany()
                .HasForeignKey(ds => ds.DeviceId)
                .OnDelete(DeleteBehavior.Restrict);

            // 7.3 DeviceSite -> Site
            builder.Entity<DeviceSite>()
                .HasOne(ds => ds.Site)
                .WithMany()
                .HasForeignKey(ds => ds.SiteId)
                .OnDelete(DeleteBehavior.Restrict);

            // ==================== تكوين Notification ====================
            builder.Entity<Notification>(entity =>
            {
                entity.HasKey(n => n.Id);

                entity.Property(n => n.Title).HasMaxLength(200).IsRequired();
                entity.Property(n => n.Message).HasMaxLength(1000).IsRequired();
                entity.Property(n => n.RelatedEntityType).HasMaxLength(100);
                entity.Property(n => n.Type).HasConversion<int>();
                entity.Property(n => n.IsRead).HasDefaultValue(false);

                // 8. Notification -> User (تُحذف إشعارات المستخدم إن حُذف حسابه)
                entity.HasOne(n => n.User)
                    .WithMany()
                    .HasForeignKey(n => n.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(n => new { n.UserId, n.IsRead });
                entity.HasIndex(n => new { n.UserId, n.CreatedAt });
            });

            // ==================== تكوين AssignedTask (لوحة المهام) ====================
            // كل العلاقات Restrict: سجل المهام يُحفظ، وحذف قسم/مكتب/موظف له مهام يُمنع برسالة واضحة
            builder.Entity<AssignedTask>(entity =>
            {
                // تعديلان متزامنان على المهمة → الثاني يفشل (DbUpdateConcurrencyException) ويُعرض برسالة
                entity.Property(t => t.RowVersion).IsRowVersion();
                entity.Property(t => t.Title).HasMaxLength(200).IsRequired();
                entity.Property(t => t.Description).HasMaxLength(4000);
                entity.Property(t => t.Priority).HasConversion<int>();
                entity.Property(t => t.Status).HasConversion<int>();
                entity.Property(t => t.TargetType).HasConversion<int>();

                entity.HasOne(t => t.Branch).WithMany().HasForeignKey(t => t.BranchId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(t => t.Department).WithMany().HasForeignKey(t => t.DepartmentId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(t => t.Office).WithMany().HasForeignKey(t => t.OfficeId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(t => t.AssigneeUser).WithMany().HasForeignKey(t => t.AssigneeUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(t => t.CreatedByUser).WithMany().HasForeignKey(t => t.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(t => t.ParentTask).WithMany(t => t.SubTasks).HasForeignKey(t => t.ParentTaskId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(t => t.ClaimedByUser).WithMany().HasForeignKey(t => t.ClaimedByUserId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(t => new { t.DepartmentId, t.Status });
                entity.HasIndex(t => new { t.OfficeId, t.Status });
                entity.HasIndex(t => new { t.AssigneeUserId, t.Status });
                entity.HasIndex(t => new { t.CreatedByUserId, t.Status });
                // مسح التذكيرات: المهام المفتوحة ذات الموعد فقط
                entity.HasIndex(t => new { t.Status, t.DueDate });
            });

            // مرفقات المهمة ومحتواها وقائمة التحقق: جزء من المهمة (تُحذف معها)، والرافع Restrict (حراسة حذف المستخدم)
            builder.Entity<AssignedTaskAttachment>(entity =>
            {
                entity.Property(a => a.FileName).HasMaxLength(200).IsRequired();
                entity.Property(a => a.ContentType).HasMaxLength(150).IsRequired();
                entity.Property(a => a.StorageKey).HasMaxLength(80);
                entity.HasIndex(a => a.StorageKey).IsUnique().HasFilter("[StorageKey] IS NOT NULL");
                entity.HasOne(a => a.AssignedTask).WithMany(t => t.Attachments).HasForeignKey(a => a.AssignedTaskId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(a => a.UploadedByUser).WithMany().HasForeignKey(a => a.UploadedByUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(a => a.Content).WithOne().HasForeignKey<AssignedTaskAttachmentContent>(c => c.AttachmentId).OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(a => a.AssignedTaskId);
                entity.HasIndex(a => a.UploadedByUserId);
            });

            builder.Entity<AssignedTaskAttachmentContent>(entity =>
            {
                entity.HasKey(c => c.AttachmentId);
                entity.Property(c => c.Data).IsRequired();
            });

            builder.Entity<AssignedTaskChecklistItem>(entity =>
            {
                entity.Property(i => i.Text).HasMaxLength(200).IsRequired();
                entity.HasOne(i => i.AssignedTask).WithMany(t => t.ChecklistItems).HasForeignKey(i => i.AssignedTaskId).OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(i => new { i.AssignedTaskId, i.SortOrder });
            });

            // قوالب المهام والمهام الدورية والروابط: القالب والرابط جزء من مالكهما، والمستخدم Restrict (حراسة حذف المستخدم)
            builder.Entity<AssignedTaskTemplate>(entity =>
            {
                entity.Property(t => t.Name).HasMaxLength(100).IsRequired();
                entity.Property(t => t.Title).HasMaxLength(200).IsRequired();
                entity.Property(t => t.Description).HasMaxLength(4000);
                entity.Property(t => t.Priority).HasConversion<int>();
                entity.HasOne(t => t.OwnerUser).WithMany().HasForeignKey(t => t.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(t => new { t.OwnerUserId, t.Name }).IsUnique();
            });

            builder.Entity<AssignedTaskTemplateItem>(entity =>
            {
                entity.Property(i => i.Text).HasMaxLength(200).IsRequired();
                entity.HasOne(i => i.Template).WithMany(t => t.Items).HasForeignKey(i => i.TemplateId).OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(i => new { i.TemplateId, i.SortOrder });
            });

            builder.Entity<AssignedTaskRecurrence>(entity =>
            {
                entity.Property(r => r.TargetType).HasConversion<int>();
                entity.Property(r => r.Frequency).HasConversion<int>();
                entity.Property(r => r.LastError).HasMaxLength(500);
                entity.HasOne(r => r.OwnerUser).WithMany().HasForeignKey(r => r.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(r => r.Template).WithMany().HasForeignKey(r => r.TemplateId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(r => new { r.IsActive, r.NextRunDate });
                entity.HasIndex(r => r.OwnerUserId);
            });

            builder.Entity<AssignedTaskLink>(entity =>
            {
                entity.Property(l => l.EntityType).HasConversion<int>();
                entity.HasOne(l => l.AssignedTask).WithMany(t => t.Links).HasForeignKey(l => l.AssignedTaskId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(l => l.CreatedByUser).WithMany().HasForeignKey(l => l.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(l => new { l.AssignedTaskId, l.EntityType, l.EntityId }).IsUnique();
                entity.HasIndex(l => new { l.EntityType, l.EntityId });
            });

            builder.Entity<AssignedTaskActivity>(entity =>
            {
                entity.Property(a => a.Text).HasMaxLength(2000);
                entity.Property(a => a.Type).HasConversion<int>();
                entity.Property(a => a.FromStatus).HasConversion<int?>();
                entity.Property(a => a.ToStatus).HasConversion<int?>();

                // السجل جزء من المهمة: يُحذف معها
                entity.HasOne(a => a.AssignedTask).WithMany(t => t.Activities)
                    .HasForeignKey(a => a.AssignedTaskId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(a => a.User).WithMany()
                    .HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(a => new { a.AssignedTaskId, a.CreatedAt });
            });

            // ==================== الصيانة: الجداول المساعدة ====================
            builder.Entity<DeviceType>(entity =>
            {
                entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
                entity.HasIndex(x => x.Name).IsUnique();
            });

            builder.Entity<DeviceCompany>(entity =>
            {
                entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
                entity.Property(x => x.Description).HasMaxLength(500);
                entity.HasIndex(x => x.Name).IsUnique();
            });

            builder.Entity<DamageType>(entity =>
            {
                entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
                entity.Property(x => x.Description).HasMaxLength(500);
                entity.HasIndex(x => x.Name).IsUnique();
            });

            builder.Entity<MaintenanceRequestStatus>(entity =>
            {
                entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
                entity.Property(x => x.Color).HasMaxLength(7).IsRequired();
                entity.Property(x => x.Stage).HasConversion<int>();
                entity.HasIndex(x => x.Name).IsUnique();
            });

            // ==================== الصيانة: أجهزة الصيانة ====================
            // الجهاز قطعة فعلية: رقمه التسلسلي فريد (فهرس فريد يخدم البحث بـ"يبدأ بـ" أيضاً — Index Seek)
            builder.Entity<DeviceMaintenance>(entity =>
            {
                entity.Property(d => d.Name).HasMaxLength(200);
                entity.Property(d => d.SerialNumber).HasMaxLength(100).IsRequired();
                entity.Property(d => d.Model).HasMaxLength(100);
                entity.Property(d => d.Description).HasMaxLength(1000);

                entity.HasOne(d => d.DeviceType).WithMany().HasForeignKey(d => d.DeviceTypeId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(d => d.DeviceCompany).WithMany().HasForeignKey(d => d.DeviceCompanyId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(d => d.SerialNumber).IsUnique();
                entity.HasIndex(d => d.Model);
            });

            // ==================== الصيانة: طلبات الصيانة ====================
            // كل العلاقات Restrict: لا يُحذف جهاز/عطل/حالة/موظف/قسم مستخدم في طلب (الحذف يُمنع برسالة واضحة)
            builder.Entity<MaintenanceRequest>(entity =>
            {
                entity.Property(r => r.ClientName).HasMaxLength(200).IsRequired();
                entity.Property(r => r.ClientPhone).HasMaxLength(30);
                entity.Property(r => r.Accessories).HasMaxLength(500);
                entity.Property(r => r.Description).HasMaxLength(2000);

                entity.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(r => r.Department).WithMany().HasForeignKey(r => r.DepartmentId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(r => r.DeviceMaintenance).WithMany().HasForeignKey(r => r.DeviceMaintenanceId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(r => r.DamageType).WithMany().HasForeignKey(r => r.DamageTypeId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(r => r.MaintenanceRequestStatus).WithMany().HasForeignKey(r => r.MaintenanceRequestStatusId).OnDelete(DeleteBehavior.Restrict);
                // موقّع ورقة التسليم ونسخة توقيعه وقت التسليم
                entity.HasOne(r => r.DeliverySigner).WithMany().HasForeignKey(r => r.DeliverySignerId).OnDelete(DeleteBehavior.Restrict);
                // العميل الموظف — طلباته في «أجهزتي في الصيانة»
                entity.HasOne(r => r.ClientUser).WithMany().HasForeignKey(r => r.ClientUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(r => new { r.ClientUserId, r.CreatedAt });
                entity.HasOne(r => r.DeliverySignature).WithMany().HasForeignKey(r => r.DeliverySignatureId).OnDelete(DeleteBehavior.Restrict);

                // ----- فهارس البحث -----
                // الرقم التسلسلي والموديل والشركة والنوع صارت في DeviceMaintenance (يُبحث عنها بالربط معه)
                entity.HasIndex(r => r.ClientName);

                // فلترة بالمعرّف + ترتيب بالأحدث (تغني عن فهرس الـ FK المنفرد)
                entity.HasIndex(r => new { r.UserId, r.CreatedAt });
                entity.HasIndex(r => new { r.DeviceMaintenanceId, r.CreatedAt }); // سجل إصلاحات الجهاز
                entity.HasIndex(r => new { r.DepartmentId, r.CreatedAt });
                entity.HasIndex(r => new { r.MaintenanceRequestStatusId, r.CreatedAt });
            });

            // ==================== الصيانة: مهام العمل ====================
            builder.Entity<MaintenanceTask>(entity =>
            {
                entity.Property(t => t.TaskLocation).HasMaxLength(200).IsRequired();
                entity.Property(t => t.RequestingParty).HasMaxLength(200).IsRequired();
                entity.Property(t => t.RequiredWork).HasMaxLength(2000).IsRequired();
                entity.Property(t => t.CompletedWorks).HasMaxLength(2000);

                entity.HasOne(t => t.User).WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(t => t.Department).WithMany().HasForeignKey(t => t.DepartmentId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(t => new { t.UserId, t.CreatedAt });
                entity.HasIndex(t => new { t.DepartmentId, t.CreatedAt });
            });

            // ==================== تكوين VacationType ====================
            builder.Entity<VacationType>(entity =>
            {
                entity.HasKey(vt => vt.Id);

                entity.Property(vt => vt.Name)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(vt => vt.Description)
                    .HasMaxLength(500);
            });

            // ==================== تكوين Vacation ====================
            builder.Entity<Vacation>(entity =>
            {
                entity.HasKey(v => v.Id);

                // ----- الخصائص -----
                entity.Property(v => v.VacReason)
                    .HasMaxLength(500);

                entity.Property(v => v.ManagerAccept)
                    .HasDefaultValue(false);

                // ⚠ لا HasDefaultValue على خصائص bool: EF يعتبر false "غير محددة" فيحذفها من INSERT
                // فتكتب قاعدة البيانات الافتراضي بدلها (كانت الإجازة غير المدفوعة تُحفظ مدفوعة —
                // أصلحته migration Fix_Vacation_Bool_Defaults). القيمة الافتراضية من مُهيّئ الـ Entity.

                // لا HasDefaultValue على الـ enum أيضاً (نفس فخ الـ bool): 0 هو الافتراضي في C# فيعتبره EF "غير محددة"
                // ويحذفه من INSERT فتكتب القاعدة حالة افتراضية بصمت. الحالة تُضبط دائماً من مُهيّئ الـ Entity
                // ومن CreateVacationCommandHandler (أزالته migration Vacation_Status_Remove_Default).
                entity.Property(v => v.Status)
                    .HasConversion<int>();   // خزّنه كـ int

                entity.Property(v => v.RejectionReason)
                    .HasMaxLength(500);

                // ----- العلاقات -----

                // 8. Vacation -> VacationType
                entity.HasOne(v => v.VacationType)
                    .WithMany()
                    .HasForeignKey(v => v.VacationTypeId)
                    .OnDelete(DeleteBehavior.Restrict);

                // 9. Vacation -> User
                entity.HasOne(v => v.User)
                    .WithMany()
                    .HasForeignKey(v => v.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // 10. Vacation -> Department
                entity.HasOne(v => v.Department)
                    .WithMany()
                    .HasForeignKey(v => v.DepartmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                // 11. Vacation -> Branch
                entity.HasOne(v => v.Branch)
                    .WithMany()
                    .HasForeignKey(v => v.BranchId)
                    .OnDelete(DeleteBehavior.Restrict);

                // علاقة RejectedByUser
                entity.HasOne(v => v.RejectedByUser)
                    .WithMany()
                    .HasForeignKey(v => v.RejectedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // من وافق في المرحلة الأولى (لا يعتمد نفس الشخص المرحلتين، ويُبلَّغ بالقرار النهائي)
                entity.HasOne(v => v.FirstApprovedByUser)
                    .WithMany()
                    .HasForeignKey(v => v.FirstApprovedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // من اعتمد نهائياً
                entity.HasOne(v => v.FinalApprovedByUser)
                    .WithMany()
                    .HasForeignKey(v => v.FinalApprovedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // التوقيع المحفوظ مع الاعتماد النهائي ومع الرفض (نسخة التوقيع وقتها — لا يتغير بعد ذلك)
                entity.HasOne(v => v.FinalApprovedSignature)
                    .WithMany()
                    .HasForeignKey(v => v.FinalApprovedSignatureId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(v => v.RejectedSignature)
                    .WithMany()
                    .HasForeignKey(v => v.RejectedSignatureId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(v => v.RequestSignature)
                    .WithMany()
                    .HasForeignKey(v => v.RequestSignatureId)
                    .OnDelete(DeleteBehavior.Restrict);

                // قراران متزامنان على نفس الطلب → الثاني يفشل (DbUpdateConcurrencyException)
                entity.Property(v => v.RowVersion).IsRowVersion();

                // فهرس على Status لتسريع الاستعلامات
                entity.HasIndex(v => v.Status);

                // ----- الفهارس (Indexes) -----
                entity.HasIndex(v => v.UserId);
                entity.HasIndex(v => v.DepartmentId);
                entity.HasIndex(v => v.BranchId);
                entity.HasIndex(v => v.StartVac);
                entity.HasIndex(v => new { v.UserId, v.StartVac, v.EndVac });
                entity.HasIndex(v => new { v.UserId, v.IsPaid });
            });

            // ==================== أجزاء الإجازة المعتمدة (الدفع الشهري) ====================
            builder.Entity<VacationSegment>(entity =>
            {
                entity.Property(s => s.StartDate).HasColumnType("date");
                entity.Property(s => s.EndDate).HasColumnType("date");

                entity.HasOne(s => s.Vacation)
                    .WithMany(v => v.Segments)
                    .HasForeignKey(s => s.VacationId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(s => new { s.VacationId, s.StartDate });
            });

            // ==================== مرفقات الإجازة: البيانات الوصفية + المحتوى في جدول مستقل ====================
            builder.Entity<VacationAttachment>(entity =>
            {
                entity.Property(a => a.FileName).HasMaxLength(200).IsRequired();
                entity.Property(a => a.ContentType).HasMaxLength(100).IsRequired();
                entity.Property(a => a.StorageKey).HasMaxLength(80);
                entity.HasIndex(a => a.StorageKey).IsUnique().HasFilter("[StorageKey] IS NOT NULL");
                entity.HasOne(a => a.Vacation)
                    .WithMany(v => v.Attachments)
                    .HasForeignKey(a => a.VacationId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(a => a.Content)
                    .WithOne()
                    .HasForeignKey<VacationAttachmentContent>(c => c.AttachmentId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
            builder.Entity<VacationAttachmentContent>(entity =>
            {
                entity.HasKey(c => c.AttachmentId);
                entity.Property(c => c.Data).IsRequired();
            });

            // ==================== العطل الرسمية ====================
            // عطلة رسمية بفترة (سجل لكل عطلة) — العطل لا تتداخل (يفحصه المعالج)، فبداية العطلة فريدة
            builder.Entity<PublicHoliday>(entity =>
            {
                entity.Property(h => h.StartDate).HasColumnType("date");
                entity.Property(h => h.EndDate).HasColumnType("date");
                entity.Property(h => h.Name).HasMaxLength(100).IsRequired();
                entity.HasIndex(h => h.StartDate).IsUnique();
                entity.HasIndex(h => new { h.EndDate, h.StartDate });
            });

            // ==================== إعدادات النظام: الرسائل الترحيبية ====================
            // رسالة عشوائية من المفعّلة مع كل تسجيل دخول (الفهرس لاختيار المفعّلة)
            builder.Entity<WelcomeMessage>(entity =>
            {
                entity.Property(m => m.Title).HasMaxLength(100).IsRequired();
                entity.Property(m => m.Message).HasMaxLength(500).IsRequired();
                entity.Property(m => m.Source).HasMaxLength(150);
                // enums كأرقام وبلا HasDefaultValue (الـ migration تملأ القديمة بـ Login/Greeting)
                entity.Property(m => m.Period).HasConversion<int>();
                entity.Property(m => m.Category).HasConversion<int>();
                entity.Property(m => m.Season).HasConversion<int>();
                entity.HasIndex(m => m.IsActive);
                entity.HasIndex(m => new { m.IsActive, m.Period });
            });

            // إعدادات الدوام ومواقيت الصلاة: صف واحد (Id = 1 تُدخله الـ migration)، UpdatedByUserId بلا FK
            builder.Entity<Domain.Entities.SystemSettings.WorkdaySettings>(entity =>
            {
                entity.Property(s => s.Id).ValueGeneratedNever();
                entity.Property(s => s.City).HasMaxLength(100).IsRequired();
                entity.Property(s => s.CalcMethod).HasConversion<int>();
                entity.Property(s => s.AsrMethod).HasConversion<int>();
            });

            // ==================== الصيانة: سجل الطلب ====================
            // طلبات التحويل: جزء من الطلب (تُحذف معه)، والمستخدمون Restrict (حماية حذف المستخدم في ExistsForUserAsync)
            builder.Entity<MaintenanceTransferRequest>(entity =>
            {
                entity.Property(t => t.Reason).HasMaxLength(500).IsRequired();
                entity.Property(t => t.DecisionNote).HasMaxLength(500);
                entity.Property(t => t.Status).HasConversion<int>();
                entity.HasOne(t => t.MaintenanceRequest).WithMany()
                    .HasForeignKey(t => t.MaintenanceRequestId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(t => t.RequestedBy).WithMany().HasForeignKey(t => t.RequestedById).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(t => t.SuggestedUser).WithMany().HasForeignKey(t => t.SuggestedUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(t => t.DecidedBy).WithMany().HasForeignKey(t => t.DecidedById).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(t => t.NewUser).WithMany().HasForeignKey(t => t.NewUserId).OnDelete(DeleteBehavior.Restrict);
                // طلب تحويل معلّق واحد على الأكثر لكل طلب صيانة
                entity.HasIndex(t => t.MaintenanceRequestId).IsUnique().HasFilter("[Status] = 1");
                entity.HasIndex(t => new { t.Status, t.CreatedAt });
            });

            // ==================== الصيانة: مخزون قطع الغيار ====================
            // مخزون لكل قسم؛ الكمية والمتوسط يتغيّران بالحركات فقط. الحركات والقطع المصروفة Restrict
            // (لا تُحذف قطعة لها حركات، ولا طلب صُرفت عليه قطع، ولا مستخدم أو قسم له سجل مخزون)
            builder.Entity<SparePart>(entity =>
            {
                entity.Property(p => p.Name).HasMaxLength(200).IsRequired();
                entity.Property(p => p.PartNumber).HasMaxLength(100);
                entity.Property(p => p.Unit).HasMaxLength(30).IsRequired();
                entity.Property(p => p.Description).HasMaxLength(1000);
                entity.Property(p => p.Quantity).HasPrecision(18, 2);
                entity.Property(p => p.MinQuantity).HasPrecision(18, 2);
                entity.Property(p => p.AverageCost).HasPrecision(18, 2);

                entity.HasOne(p => p.Department).WithMany().HasForeignKey(p => p.DepartmentId).OnDelete(DeleteBehavior.Restrict);

                // اسم القطعة فريد داخل مخزون القسم
                entity.HasIndex(p => new { p.DepartmentId, p.Name }).IsUnique();
                entity.HasIndex(p => p.PartNumber);
                entity.ToTable(t => t.HasCheckConstraint("CK_SpareParts_Quantity", "[Quantity] >= 0"));
            });

            // التوافق جزء من القطعة، وحذف نوع/شركة يزيل التوافق فقط
            builder.Entity<SparePartDeviceType>(entity =>
            {
                entity.HasKey(x => new { x.SparePartId, x.DeviceTypeId });
                entity.HasOne(x => x.SparePart).WithMany(p => p.DeviceTypes).HasForeignKey(x => x.SparePartId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(x => x.DeviceType).WithMany().HasForeignKey(x => x.DeviceTypeId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<SparePartDeviceCompany>(entity =>
            {
                entity.HasKey(x => new { x.SparePartId, x.DeviceCompanyId });
                entity.HasOne(x => x.SparePart).WithMany(p => p.DeviceCompanies).HasForeignKey(x => x.SparePartId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(x => x.DeviceCompany).WithMany().HasForeignKey(x => x.DeviceCompanyId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<SparePartMovement>(entity =>
            {
                entity.Property(m => m.Type).HasConversion<int>();
                entity.Property(m => m.Quantity).HasPrecision(18, 2);
                entity.Property(m => m.UnitCost).HasPrecision(18, 2);
                entity.Property(m => m.BalanceAfter).HasPrecision(18, 2);
                entity.Property(m => m.Note).HasMaxLength(500);

                entity.HasOne(m => m.SparePart).WithMany().HasForeignKey(m => m.SparePartId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(m => m.MaintenanceRequest).WithMany().HasForeignKey(m => m.MaintenanceRequestId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(m => new { m.SparePartId, m.CreatedAt });
                entity.HasIndex(m => new { m.Type, m.Date });
            });

            builder.Entity<MaintenanceRequestPart>(entity =>
            {
                entity.Property(p => p.Quantity).HasPrecision(18, 2);
                entity.Property(p => p.UnitCost).HasPrecision(18, 2);

                entity.HasOne(p => p.MaintenanceRequest).WithMany().HasForeignKey(p => p.MaintenanceRequestId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.SparePart).WithMany().HasForeignKey(p => p.SparePartId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.IssuedBy).WithMany().HasForeignKey(p => p.IssuedById).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(p => p.MaintenanceRequestId);
                entity.HasIndex(p => new { p.SparePartId, p.IssuedAt });
            });

            builder.Entity<MaintenanceRequestActivity>(entity =>
            {
                entity.Property(a => a.Text).HasMaxLength(500);
                entity.Property(a => a.Type).HasConversion<int>();

                // السجل جزء من الطلب: يُحذف معه
                entity.HasOne(a => a.MaintenanceRequest).WithMany()
                    .HasForeignKey(a => a.MaintenanceRequestId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(a => a.User).WithMany()
                    .HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(a => new { a.MaintenanceRequestId, a.CreatedAt });
            });

            // ==================== قوائم المهام الشخصية ====================
            // قائمة شخصية: تُحذف مع صاحبها (مثل الإشعارات)، واسمها فريد داخل قوائمه
            builder.Entity<ToDoList>(entity =>
            {
                entity.Property(l => l.Name).HasMaxLength(200).IsRequired();
                entity.Property(l => l.Description).HasMaxLength(2000);
                entity.Property(l => l.Color).HasMaxLength(20);
                entity.Property(l => l.Icon).HasMaxLength(16);

                entity.HasOne(l => l.User).WithMany()
                    .HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(l => new { l.UserId, l.Name }).IsUnique();
            });

            // بند القائمة: جزء منها (يُحذف معها)
            builder.Entity<ToDoItem>(entity =>
            {
                entity.Property(i => i.Title).HasMaxLength(200).IsRequired();
                entity.Property(i => i.Note).HasMaxLength(1000);
                entity.Property(i => i.Color).HasMaxLength(10);
                entity.Property(i => i.Repeat).HasConversion<int?>();
                entity.HasOne(i => i.ToDoList).WithMany(l => l.Items)
                    .HasForeignKey(i => i.ToDoListId).OnDelete(DeleteBehavior.Cascade);
                // حذف المهمة من لوحة المهام لا يمنع ولا يحذف بند المفكرة: يُفكّ الربط فقط
                entity.HasOne(i => i.LinkedTask).WithMany()
                    .HasForeignKey(i => i.LinkedTaskId).OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(i => new { i.ToDoListId, i.SortOrder });
                // مسح «اليوم» والتذكيرات: غير المنجزة ذات الموعد
                entity.HasIndex(i => new { i.IsDone, i.DueDate });
            });

            // ==================== توقيع المستخدم ====================
            // نسخ التوقيع: لكل مستخدم عدة نسخ، واحدة حالية على الأكثر (فهرس فريد مُرشَّح)
            builder.Entity<UserSignature>(entity =>
            {
                entity.HasKey(s => s.Id);
                entity.HasOne(s => s.User).WithMany()
                    .HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(s => s.UserId).IsUnique().HasFilter("[IsCurrent] = 1");
            });

            // ==================== فرع الدراسات المركزية ====================
            CentralStudiesModel.Configure(builder);

            // ==================== فرع الإشراف الهندسي ====================
            EngineeringSupervisionModel.Configure(builder);
        }
    }
}
