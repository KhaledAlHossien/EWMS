using Application.Common;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.Notifications;

namespace Application.Features.EngineeringSupervision.Visits
{
    /// <summary>إشعارات من يخرج إلى الزيارة: كُلّف بها، أو تغيّر موعدها، أو لم يعد مكلفاً بها. ومن فعل ذلك لا يُشعَر</summary>
    public class SupervisionVisitNotices
    {
        private readonly SupervisionKit _kit;

        public SupervisionVisitNotices(SupervisionKit kit) => _kit = kit;

        /// <summary>موظفو الزيارة (الأسماء المكتوبة لا حسابات لها)</summary>
        public static List<int> StaffOf(SupervisionDocument document) =>
            document.Approvals.Where(a => a.UserId != null).Select(a => a.UserId!.Value).ToList();

        /// <summary>زيارة تمت ثم سُجّلت لا يُطلب طبع ورقتها، بل إدخال نتائجها</summary>
        public Task AssignedAsync(SupervisionDocument document, IEnumerable<int> staff, Viewer viewer, DateTime now) =>
            document.Visit!.PlannedAt > now
                ? SendAsync(document, staff, viewer, now, "كُلّفت بزيارة ميدانية",
                    $"{Label(document)} — الموعد {When(document)}. اطبع نموذج الزيارة قبل الخروج، وأدخل نتائجها بعد العودة")
                : SendAsync(document, staff, viewer, now, "زيارة ميدانية تنتظر نتائجها",
                    $"{Label(document)} — سُجّلت باسمك بتاريخ {When(document)}. أدخل نتائجها");

        public Task RescheduledAsync(SupervisionDocument document, IEnumerable<int> staff, Viewer viewer, DateTime now) =>
            SendAsync(document, staff, viewer, now, "تغيّر موعد زيارة ميدانية", $"{Label(document)} — الموعد الجديد {When(document)}");

        public Task DismissedAsync(SupervisionDocument document, IEnumerable<int> staff, Viewer viewer, DateTime now, string reason) =>
            SendAsync(document, staff, viewer, now, "لم تعد مكلفاً بزيارة ميدانية", $"{Label(document)} — الموعد {When(document)}. {reason}");

        private Task SendAsync(SupervisionDocument document, IEnumerable<int> staff, Viewer viewer, DateTime now, string title, string message) =>
            _kit.NotifyAsync(staff.Where(id => id != viewer.Id), NotificationType.SupervisionVisitAssigned, title, message, SupervisionKit.VisitNotice, document.Id, now);

        private static string When(SupervisionDocument document) => document.Visit!.PlannedAt.ToString("yyyy/MM/dd HH:mm");

        private static string Label(SupervisionDocument document) =>
            $"{SupervisionDocumentSupport.ProjectText(document)}: الزيارة {document.Number} للعقد {SupervisionContractSupport.Label(document.Contract!)}";
    }
}
