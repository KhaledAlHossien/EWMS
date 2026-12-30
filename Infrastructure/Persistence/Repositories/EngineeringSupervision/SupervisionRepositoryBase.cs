using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    /// <summary>
    /// أساس مستودعات الإشراف: الحفظ مع تحويل أخطاء القاعدة المتوقعة إلى رسائل عربية (تعديل متزامن، قيمة فريدة مكررة من
    /// حفظين في اللحظة نفسها، قيد علاقة أو CHECK).
    /// </summary>
    public abstract class SupervisionRepositoryBase
    {
        protected readonly DataContext _context;

        protected SupervisionRepositoryBase(DataContext context) => _context = context;

        /// <summary>
        /// وثيقة العقد الواحدة من نوع (انتهاء الأعمال، أو محضر استلام غير مرفوض) كما يُشار إليها في نماذج الاستلام والمطابقات:
        /// مؤرشفة بتاريخ مؤثر، ولا يقبل فهرسها ثانية على العقد نفسه.
        /// </summary>
        protected async Task<Dictionary<int, SupervisionPaperRow>> MilestonesAsync(IEnumerable<int> contractIds, SupervisionDocumentKind kind)
        {
            var ids = contractIds.Distinct().ToList();
            if (ids.Count == 0) return [];
            return (await _context.SupervisionDocuments.AsNoTracking()
                    .Where(d => d.ContractId != null && ids.Contains(d.ContractId.Value) && d.Kind == kind
                        && d.Status == SupervisionDocumentStatus.Archived && d.EffectiveDate != null)
                    .Select(d => new { ContractId = d.ContractId!.Value, Number = d.PaperNumber ?? d.Number, d.DocumentDate }).ToListAsync())
                .ToDictionary(d => d.ContractId, d => new SupervisionPaperRow(d.Number, d.DocumentDate));
        }

        /// <summary>عقود تُنفَّذ (وفيها وحدها تُضاف الأوامر) غيّرت أوامر معتمدة قيمتها، بما بلغته من حدها</summary>
        protected static Task<List<SupervisionChangeLimitRow>> ChangedAsync(IQueryable<SupervisionContract> contracts) => contracts
            .Where(c => (c.Status == SupervisionContractStatus.Running || c.Status == SupervisionContractStatus.WorksEnded) && (c.ChangeIncreases > 0 || c.ChangeDecreases > 0))
            .Select(c => new SupervisionChangeLimitRow(c.Id, c.Number, c.Title, c.Contractor.Name, c.Project.BranchId, c.ProjectId, c.Project.Code, c.Project.Name,
                c.Currency, c.Value, c.ChangeLimitPercent, c.ChangeIncreases, c.ChangeDecreases)).ToListAsync();

        /// <summary>يجعل نسخة السجل التي رآها المستخدم هي المرجع، فيفشل الحفظ إن عدّله غيره بعدها</summary>
        protected void ExpectVersion<T>(T entity, byte[]? expectedRowVersion) where T : class
        {
            if (expectedRowVersion is not { Length: > 0 }) return;
            var entry = _context.Entry(entity);
            var version = entry.Property<byte[]>("RowVersion");
            if (entry.State != EntityState.Added && !expectedRowVersion.AsSpan().SequenceEqual(version.CurrentValue))
                throw new SupervisionConflictException(Changed, isStale: true);
            version.OriginalValue = expectedRowVersion;
        }

        private const string Changed = "عدّل مستخدم آخر هذا السجل بعد أن فتحته — أعد تحميله ثم أعد المحاولة";

        /// <summary>عملية تعاقد أو عقد تغيّرت حالته، بنفسه أو بأثر وثيقة أو عقد: يُكتب منذ متى</summary>
        private void StampStatusDates()
        {
            var now = DateTime.Now;
            foreach (var entry in _context.ChangeTracker.Entries<ISupervisionStatusDated>())
            {
                if (entry.State == EntityState.Added) entry.Entity.StatusSince = entry.Entity.CreatedAt;
                else if (entry.State == EntityState.Modified && entry.Property("Status") is var status && !Equals(status.OriginalValue, status.CurrentValue))
                    entry.Entity.StatusSince = now;
            }
        }

        protected async Task SaveChangesAsync(CancellationToken ct = default)
        {
            StampStatusDates();
            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new SupervisionConflictException(Changed);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 } sql)
            {
                throw new InvalidOperationException(DuplicateMessage(sql.Message));
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
            {
                throw new InvalidOperationException("لا يمكن الحفظ: السجل مرتبط بسجلات أخرى أو يخالف قيود البيانات");
            }
            catch (Exception ex) when (IsDeadlock(ex))
            {
                throw new SupervisionConflictException("عمل مستخدم آخر على السجلات نفسها في اللحظة نفسها، فلم يُحفظ شيء — أعد المحاولة");
            }
        }

        /// <summary>
        /// علامة «أُرسل التنبيه» يكتبها العامل. تعديل مستخدم للسجل في اللحظة نفسها لا يُفشلها (تُكتب على النسخة الجديدة)،
        /// وإلا توقفت بقية التنبيهات وتكرر الإشعار نفسه في الدورة التالية.
        /// </summary>
        protected async Task MarkAsync<T>(IQueryable<T> query, Action<T> mark) where T : class
        {
            for (var attempt = 1; ; attempt++)
            {
                var rows = await query.ToListAsync();
                rows.ForEach(mark);
                try
                {
                    await _context.SaveChangesAsync();
                    return;
                }
                catch (DbUpdateConcurrencyException) when (attempt < 20)
                {
                    foreach (var row in rows) _context.Entry(row).State = EntityState.Detached;
                }
            }
        }

        /// <summary>حفظان متزامنان على سجلات مترابطة (حذف نسخة من جدول الكميات مع ربط عقد بها): توقف القاعدة أحدهما كاملاً</summary>
        protected static bool IsDeadlock(Exception? ex)
        {
            for (; ex != null; ex = ex.InnerException)
                if (ex is SqlException { Number: 1205 }) return true;
            return false;
        }

        /// <summary>الفحص قبل الحفظ يغطي الحالة العادية؛ هذه لحفظين متزامنين بالقيمة نفسها، بحسب الفهرس الذي رفضها</summary>
        public static string DuplicateMessage(string sqlMessage)
        {
            if (sqlMessage.Contains("IX_SupervisionProjects_StudyProjectId"))
                return "فُتح لهذه الدراسة مشروع إشراف مسبقاً — مشروع واحد لكل دراسة";
            if (sqlMessage.Contains("IX_SupervisionProjects_BranchId_Code"))
                return "كود المشروع مستخدم في مشروع إشراف آخر";
            if (sqlMessage.Contains("IX_SupervisionContracts_Number"))
                return "رقم العقد مستخدم في عقد آخر";
            if (sqlMessage.Contains("IX_SupervisionContractItems_ContractId_BoqItemId"))
                return "بند من جدول الكميات مكرر في العقد — يُدرج مرة واحدة";
            if (sqlMessage.Contains("IX_SupervisionBoqs_"))
                return "أضاف مستخدم آخر نسخة من جدول الكميات في اللحظة نفسها — أعد تحميل الصفحة ثم أعد المحاولة";
            if (sqlMessage.Contains("IX_SupervisionContractors_NationalId"))
                return "الرقم الوطني مسجّل لمقاول آخر";
            if (sqlMessage.Contains("IX_SupervisionContractors_CommercialRegister"))
                return "رقم السجل التجاري مسجّل لمقاول آخر";
            if (sqlMessage.Contains("IX_SupervisionExecutingBranches_BranchId_Name"))
                return "اسم الفرع التنفيذي موجود في القائمة";
            if (sqlMessage.Contains("IX_SupervisionDocuments_Milestone"))
                return "أرشف مستخدم آخر وثيقة من النوع نفسه لهذا العقد في اللحظة نفسها — لكل عقد أمر مباشرة واحد وكتاب انتهاء واحد واستلام مؤقت ونهائي واحد";
            if (sqlMessage.Contains("IX_SupervisionDocuments_Penalty"))
                return "أضاف مستخدم آخر كتاب غرامة لهذا العقد في اللحظة نفسها — لكل عقد كتاب واحد";
            if (sqlMessage.Contains("IX_SupervisionDocuments_Annex"))
                return "أضاف مستخدم آخر ملحقاً لأمر التغيير نفسه في اللحظة نفسها — لكل أمر ملحق واحد";
            if (sqlMessage.Contains("IX_SupervisionContractChangeLines_"))
                return "بند من العقد مكرر في أمر التغيير — يُدرج مرة واحدة";
            if (sqlMessage.Contains("IX_SupervisionApprovals_"))
                return "أُرسلت الوثيقة للتوقيع في اللحظة نفسها من مستخدم آخر — أعد تحميل الصفحة";
            if (sqlMessage.Contains("IX_SupervisionPriceMatchLines_"))
                return "بند من العقد مكرر في المطابقة — يُدرج مرة واحدة";
            if (sqlMessage.Contains("IX_SupervisionFindings_ContractId_RefNumber"))
                return "أضاف مستخدم آخر ملاحظة على العقد في اللحظة نفسها، فلم يُحفظ شيء — أعد المحاولة";
            if (sqlMessage.Contains("IX_SupervisionFindingFollowUps_"))
                return "سجّل مستخدم آخر متابعة للملاحظة نفسها في اللحظة نفسها — أعد تحميل الصفحة ثم أعد المحاولة";
            if (sqlMessage.Contains("IX_SupervisionQuantityLines_"))
                return "بند من العقد مكرر في المحضر — يُدرج مرة واحدة";
            if (sqlMessage.Contains("IX_SupervisionBids_TenderId_ContractorId"))
                return "للمقاول عرض مسجّل في هذه العملية — لكل مقاول عرض واحد";
            if (sqlMessage.Contains("IX_SupervisionBids_"))
                return "سجّل مستخدم آخر عرضاً أو ترسية في العملية نفسها في اللحظة نفسها، فلم يُحفظ شيء — أعد المحاولة";
            if (sqlMessage.Contains("IX_SupervisionTenders_PreviousTenderId"))
                return "أُعيد طرح هذه العملية مسبقاً — تُعاد مرة واحدة، ثم تُعاد التي بعدها";
            if (sqlMessage.Contains("IX_SupervisionContracts_TenderId"))
                return "أنشأ مستخدم آخر عقد هذه العملية في اللحظة نفسها — لكل عملية عقد واحد";
            if (sqlMessage.Contains("IX_SupervisionChecklistAnswers_"))
                return "حفظ مستخدم آخر بطاقة التحقق في اللحظة نفسها — أعد تحميل الصفحة ثم أعد المحاولة";
            if (sqlMessage.Contains("PK_SupervisionSettings"))
                return "حفظ مستخدم آخر إعدادات الفرع في اللحظة نفسها — أعد تحميل الصفحة ثم أعد المحاولة";
            return "القيمة مستخدمة في سجل آخر (رقم أو كود أو اسم مكرر) — راجع البيانات وأعد المحاولة";
        }
    }
}
