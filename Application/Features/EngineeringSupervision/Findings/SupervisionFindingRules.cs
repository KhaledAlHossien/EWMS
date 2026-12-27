using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Findings
{
    /// <summary>
    /// حالة الملاحظة تُحسب من متابعاتها بترتيب زياراتها («لا تُغلق الملاحظة إلا بعد التحقق من المعالجة وتوثيق الدليل، وما لم
    /// يُعالج يُرحّل بالمرجع نفسه» — النموذج P_03). زيارة أقدم قد تُدخل متأخرة، فالترتيب بتاريخ الزيارة لا بوقت الإدخال.
    /// </summary>
    public static class SupervisionFindingRules
    {
        public static DateTime VisitedAt(SupervisionDocument document) => document.Visit?.VisitedAt ?? document.DocumentDate;

        /// <summary>يعيد حساب الحالة والموعد المعمول به ووثيقة الإغلاق؛ وموعد جديد أو إعادة فتح يعيدان التنبيه</summary>
        public static void Refresh(SupervisionFinding finding, DateTime now)
        {
            // وثيقة لم تُحفظ بعد (رقمها 0) هي الأحدث
            var followUps = finding.FollowUps.OrderBy(f => VisitedAt(f.Document)).ThenBy(f => f.DocumentId == 0).ThenBy(f => f.DocumentId).ToList();
            var closing = followUps.LastOrDefault(f => f.Result == SupervisionFollowUpResult.Closed);
            var due = followUps.LastOrDefault(f => f.DueDate != null)?.DueDate ?? finding.FirstDueDate;
            var status = closing == null ? SupervisionFindingStatus.Open : SupervisionFindingStatus.Closed;
            if (finding.Status == status && finding.DueDate == due && finding.ClosedInDocumentId == closing?.DocumentId) return;

            finding.OverdueNotifiedAt = null;
            finding.Status = status;
            finding.DueDate = due;
            // التي لم تُحفظ بعد لا رقم لها: الربط بها نفسها
            (finding.ClosedInDocumentId, finding.ClosedIn) = (closing?.DocumentId, closing?.Document);
            finding.UpdatedAt = now;
        }

        public static bool IsOverdue(SupervisionFindingStatus status, DateTime? due, DateTime today) =>
            status == SupervisionFindingStatus.Open && due < today.Date;

        /// <summary>الأسماء والتأخر</summary>
        public static SupervisionFindingDto Complete(SupervisionFindingDto dto, DateTime today)
        {
            var status = (SupervisionFindingStatus)dto.Status;
            dto.PriorityName = SupervisionRules.Name((SupervisionFindingPriority)dto.Priority);
            dto.StatusName = SupervisionRules.Name(status);
            dto.IsOverdue = IsOverdue(status, dto.DueDate, today);
            dto.OverdueDays = dto.IsOverdue ? (today.Date - dto.DueDate!.Value.Date).Days : 0;
            return dto;
        }
    }
}
