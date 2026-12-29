using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;

namespace Application.Features.EngineeringSupervision
{
    /// <summary>تنبيهات عمليات التعاقد: موعد فض بلا لجنة سارية، وعروض انتهى تقديمها ولم تُفتح، ومهلة اعتراض أو مهلة فائز انتهت</summary>
    public sealed partial class SupervisionAlerts
    {
        /// <summary>لجنة الفض يُسأل عنها قبل نهاية التقديم بيومين: قرارها يحتاج توقيع رئيس الفرع</summary>
        private const int CommitteeNoticeDays = 2;

        private async Task<int> TendersAsync(DateTime now)
        {
            var sent = 0;
            foreach (var t in await _tenders.GetAlertRowsAsync(now.AddDays(CommitteeNoticeDays), now.Date))
                sent += t.Status == SupervisionTenderStatus.Receiving
                    ? await CommitteeMissingAsync(t, now) + await OpeningDueAsync(t, now)
                    : await DeadlinePassedAsync(t, now);
            return sent;
        }

        private async Task<int> CommitteeMissingAsync(SupervisionTenderAlertRow t, DateTime now)
        {
            if (t.CommitteeAlertAt != null) return 0;
            var kind = SupervisionTenderDocumentRules.CommitteeOf(SupervisionTenderRules.PhaseOf(SupervisionTenderRules.FirstOpening(t.Path))!.Value);
            if (await _tenders.HasCommitteeAsync(t.BranchId, kind, t.ClosesAt.Date)) return 0;
            var sent = await TellTenderAsync(t, "لجنة فض العروض لم تُشكَّل",
                $"نهاية التقديم {t.ClosesAt:yyyy/MM/dd HH:mm} ولا قرار سارٍ في الفرع ({SupervisionRules.Name(kind)}) — أعضاؤه يوقّعون محضر الجلسة", now, SupervisionPermissions.EditTender);
            if (sent > 0) await _tenders.MarkAlertsAsync(t.TenderId, now, null, null);
            return sent;
        }

        private async Task<int> OpeningDueAsync(SupervisionTenderAlertRow t, DateTime now)
        {
            if (now < t.ClosesAt) return 0;
            var sent = await TellTenderAsync(t, "انتهى تقديم العروض ولم تُفتح",
                $"انتهى التقديم في {t.ClosesAt:yyyy/MM/dd HH:mm} — ابدأ الفتح، أو مدّد التقديم، أو أعلن الفشل إن لم يصل عرض", now, SupervisionPermissions.EvaluateBid);
            if (sent > 0) await _tenders.MarkAlertsAsync(t.TenderId, null, now, null);
            return sent;
        }

        private async Task<int> DeadlinePassedAsync(SupervisionTenderAlertRow t, DateTime now)
        {
            var sent = t.Status == SupervisionTenderStatus.ObjectionPeriod
                ? await TellTenderAsync(t, "انتهت مهلة الاعتراض", "انتهت مهلة الاعتراض على النتيجة الفنية — يُفتح المالي بعد البت في التظلمات إن وُجدت", now, SupervisionPermissions.EvaluateBid)
                : await TellTenderAsync(t, "انتهت مهلة الفائز ولم يُوقَّع العقد",
                    $"انتهت مهلة استكمال التعاقد في {t.AwardDeadline:yyyy/MM/dd} — وقّع العقد، أو سجّل انسحاب الفائز", now, SupervisionPermissions.CloseTender);
            if (sent > 0) await _tenders.MarkAlertsAsync(t.TenderId, null, null, now);
            return sent;
        }

        /// <summary>متابع المشروع، ومعه أصحاب الخطوة المتأخرة؛ وإن لم يكن أحد منهما فمن يعدّل العمليات</summary>
        private async Task<int> TellTenderAsync(SupervisionTenderAlertRow t, string title, string message, DateTime now, string permission)
        {
            var recipients = (await _kit.FollowerOrHoldersAsync(t.FollowerUserId, t.BranchId, SupervisionPermissions.EditTender))
                .Concat((await _kit.HoldersAsync(t.BranchId, permission)).Select(u => u.Id)).Distinct().ToList();
            return recipients.Count == 0 ? 0 : await _kit.NotifyAsync(recipients, NotificationType.SupervisionTenderAlert, title,
                $"{t.Number} — {t.Title} ({t.ProjectCode} — {t.ProjectName}): {message}", SupervisionKit.TenderNotice, t.TenderId, now);
        }
    }
}
