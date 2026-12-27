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

        /// <summary>يجعل نسخة السجل التي رآها المستخدم هي المرجع، فيفشل الحفظ إن عدّله غيره بعدها</summary>
        protected void ExpectVersion<T>(T entity, byte[]? expectedRowVersion) where T : class
        {
            if (expectedRowVersion is { Length: > 0 })
                _context.Entry(entity).Property("RowVersion").OriginalValue = expectedRowVersion;
        }

        protected async Task SaveChangesAsync(CancellationToken ct = default)
        {
            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new InvalidOperationException("عدّل مستخدم آخر هذا السجل بعد أن فتحته — أعد تحميله ثم أعد المحاولة");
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
                throw new InvalidOperationException("عمل مستخدم آخر على السجلات نفسها في اللحظة نفسها، فلم يُحفظ شيء — أعد المحاولة");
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
                catch (DbUpdateConcurrencyException) when (attempt < 5)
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
                return "أرشف مستخدم آخر وثيقة من النوع نفسه لهذا العقد في اللحظة نفسها — لكل عقد أمر مباشرة واحد وكتاب انتهاء واحد";
            if (sqlMessage.Contains("IX_SupervisionFindings_ContractId_RefNumber"))
                return "أضاف مستخدم آخر ملاحظة على العقد في اللحظة نفسها، فلم يُحفظ شيء — أعد المحاولة";
            if (sqlMessage.Contains("IX_SupervisionFindingFollowUps_"))
                return "سجّل مستخدم آخر متابعة للملاحظة نفسها في اللحظة نفسها — أعد تحميل الصفحة ثم أعد المحاولة";
            if (sqlMessage.Contains("IX_SupervisionQuantityLines_"))
                return "بند من العقد مكرر في المحضر — يُدرج مرة واحدة";
            if (sqlMessage.Contains("PK_SupervisionSettings"))
                return "حفظ مستخدم آخر إعدادات الفرع في اللحظة نفسها — أعد تحميل الصفحة ثم أعد المحاولة";
            return "القيمة مستخدمة في سجل آخر (رقم أو كود أو اسم مكرر) — راجع البيانات وأعد المحاولة";
        }
    }
}
