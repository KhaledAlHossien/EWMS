using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;

namespace Application.Features.EngineeringSupervision
{
    /// <summary>تنبيهات عمليات التعاقد: موعد فض بلا لجنة سارية، وعروض انتهى تقديمها ولم تُفتح، ومهلة فائز اقتربت، ومهلة اعتراض أو فائز انتهت</summary>
    public sealed partial class SupervisionAlerts
    {
        /// <summary>لجنة الفض يُسأل عنها قبل نهاية التقديم بيومين: قرارها يحتاج توقيع رئيس الفرع</summary>
        private const int CommitteeNoticeDays = 2;

        private async Task<int> TendersAsync(DateTime now)
        {
            var sent = 0;
            foreach (var t in await _tenders.GetAlertRowsAsync(now.AddDays(CommitteeNoticeDays), now.Date.AddDays(SupervisionContractStepRules.NoticeDays), now.Date))
                sent += t.Status switch
                {
                    SupervisionTenderStatus.Receiving => await CommitteeMissingAsync(t, now) + await OpeningDueAsync(t, now),
                    SupervisionTenderStatus.Awarded when t.AwardDeadline >= now.Date => await SigningDueAsync(t, now),
                    _ => await DeadlinePassedAsync(t, now)
                };
            return sent;
        }

        private async Task<int> CommitteeMissingAsync(SupervisionTenderAlertRow t, DateTime now)
        {
            if (t.CommitteeAlertAt != null) return 0;
            var kind = SupervisionTenderDocumentRules.CommitteeOf(SupervisionTenderRules.PhaseOf(SupervisionTenderRules.FirstOpening(t.Path))!.Value);
            if (await _tenders.HasCommitteeAsync(t.BranchId, kind, t.ClosesAt.Date)) return 0;
            var sent = await TellTenderAsync(t, "لجنة فض العروض لم تُشكَّل",
                $"نهاية التقديم {t.ClosesAt:yyyy/MM/dd HH:mm} ولا قرار سارٍ في الفرع ({SupervisionRules.Name(kind)}) — أعضاؤه يوقّعون محضر الجلسة", now, SupervisionPermissions.EditTender);
            if (sent > 0) await _tenders.MarkAlertsAsync(t.TenderId, committee: now);
            return sent;
        }

        private async Task<int> OpeningDueAsync(SupervisionTenderAlertRow t, DateTime now)
        {
            if (now < t.ClosesAt) return 0;
            var sent = await TellTenderAsync(t, "انتهى تقديم العروض ولم تُفتح",
                $"انتهى التقديم في {t.ClosesAt:yyyy/MM/dd HH:mm} — ابدأ الفتح، أو مدّد التقديم، أو أعلن الفشل إن لم يصل عرض", now, SupervisionPermissions.EvaluateBid);
            if (sent > 0) await _tenders.MarkAlertsAsync(t.TenderId, opening: now);
            return sent;
        }

        /// <summary>موعد توقيع عقد الترسية هو مهلة الفائز؛ وإن لم يُنشأ العقد بعد فلمن ينشئه أيضاً</summary>
        private async Task<int> SigningDueAsync(SupervisionTenderAlertRow t, DateTime now)
        {
            var created = await _tenders.GetContractAsync(t.TenderId) != null;
            var limit = $"مهلة الفائز حتى {t.AwardDeadline:yyyy/MM/dd} ({SupervisionContractStepRules.Left(t.AwardDeadline!.Value, now)})";
            var sent = created
                ? await TellTenderAsync(t, "اقترب موعد توقيع عقد ترسية", $"{limit} والعقد لم يُوقَّع بعد", now, SupervisionPermissions.SignContract)
                : await TellTenderAsync(t, "اقترب موعد توقيع عقد ترسية", $"{limit} ولم يُنشأ العقد بعد", now, SupervisionPermissions.CreateContract, SupervisionPermissions.SignContract);
            if (sent > 0) await _tenders.MarkAlertsAsync(t.TenderId, signing: now);
            return sent;
        }

        private async Task<int> DeadlinePassedAsync(SupervisionTenderAlertRow t, DateTime now)
        {
            var sent = t.Status == SupervisionTenderStatus.ObjectionPeriod
                ? await TellTenderAsync(t, "انتهت مهلة الاعتراض", "انتهت مهلة الاعتراض على النتيجة الفنية — يُفتح المالي بعد البت في التظلمات إن وُجدت", now, SupervisionPermissions.EvaluateBid)
                : await TellTenderAsync(t, "انتهت مهلة الفائز ولم يُوقَّع العقد",
                    $"انتهت مهلة استكمال التعاقد في {t.AwardDeadline:yyyy/MM/dd} — وقّع العقد، أو سجّل انسحاب الفائز", now, SupervisionPermissions.CloseTender);
            if (sent > 0) await _tenders.MarkAlertsAsync(t.TenderId, deadline: now);
            return sent;
        }

        /// <summary>متابع المشروع، ومعه أصحاب الخطوة المتأخرة؛ وإن لم يكن أحد منهما فمن يعدّل العمليات</summary>
        private async Task<int> TellTenderAsync(SupervisionTenderAlertRow t, string title, string message, DateTime now, params string[] permissions)
        {
            var recipients = (await _kit.FollowerOrHoldersAsync(t.FollowerUserId, t.BranchId, SupervisionPermissions.EditTender))
                .Concat((await _kit.HoldersAsync(t.BranchId, permissions)).Select(u => u.Id)).Distinct().ToList();
            return recipients.Count == 0 ? 0 : await _kit.NotifyAsync(recipients, NotificationType.SupervisionTenderAlert, title,
                $"{t.Number} — {t.Title} ({t.ProjectCode} — {t.ProjectName}): {message}", SupervisionKit.TenderNotice, t.TenderId, now);
        }
    }
}
