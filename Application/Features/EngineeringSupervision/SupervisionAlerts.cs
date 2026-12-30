using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;

namespace Application.Features.EngineeringSupervision
{
    /// <summary>
    /// تنبيهات الإشراف الدورية (يستدعيها TaskReminderWorker بلا مستخدم حالي)، لمتابع المشروع أو لمن يعدّل سجله حين لا متابع:
    /// - قرب انتهاء كفالة محجوزة: مرتان بمدتي الإعدادات (30 ثم 15 يوماً افتراضاً)، مرة لكل تاريخ انتهاء. ما فات موعده الأول
    ///   أو انتهى أصلاً يُرسل له الثاني وحده.
    /// - مشروع جارٍ انقطع تحديثه مدة الإعدادات (30 يوماً): مرة لكل انقطاع، فالعمل ميداني ويُدخل بعد العودة.
    /// - العقود (SupervisionAlerts.Contracts.cs): مدة العقد عند 25% و50% و75% وقرب نهايتها وانتهائها، ونتائج زيارة لم تُدخل بعد
    ///   مهلتها، وموعد الزيارة التالية، وملاحظات فات موعد معالجتها، وقرب نهاية الضمان. مرة لكل منها.
    /// - غرامة عقد جارٍ بلغت سقفها (يُنظر في إنذار مقاوله)، ومهلة إنذار انتهت. مرة لكل منهما.
    /// - خطوات العقد (SupervisionAlerts.Contracts.cs): توقيع أو تصديق أو أمر مباشرة اقترب موعده، ومقاول لم يظهر بدء عمله. مرة لكل خطوة.
    /// - عمليات التعاقد (SupervisionAlerts.Tenders.cs): موعد فض بلا لجنة، وفتح تأخر، ومهلة فائز اقتربت، ومهلة انتهت.
    /// من لا مستقبِل له لا يُعلَّم مُرسلاً، فيصل حين يوجد متابع أو صاحب صلاحية.
    /// </summary>
    public sealed partial class SupervisionAlerts
    {
        private readonly ISupervisionGuaranteeService _guarantees;
        private readonly ISupervisionProjectService _projects;
        private readonly ISupervisionContractService _contracts;
        private readonly ISupervisionVisitService _visits;
        private readonly ISupervisionFindingService _findings;
        private readonly ISupervisionTenderService _tenders;
        private readonly ISupervisionWarningService _warnings;
        private readonly SupervisionKit _kit;

        public SupervisionAlerts(ISupervisionGuaranteeService guarantees, ISupervisionProjectService projects, ISupervisionContractService contracts,
            ISupervisionVisitService visits, ISupervisionFindingService findings, ISupervisionTenderService tenders, ISupervisionWarningService warnings,
            SupervisionKit kit)
        {
            _guarantees = guarantees;
            _projects = projects;
            _contracts = contracts;
            _visits = visits;
            _findings = findings;
            _tenders = tenders;
            _warnings = warnings;
            _kit = kit;
        }

        public async Task<int> RunAsync(DateTime now) =>
            await GuaranteesAsync(now) + await StaleProjectsAsync(now)
            + await ContractTimeAsync(now) + await WarningDeadlinesAsync(now) + await VisitResultsAsync(now) + await NextVisitsAsync(now) + await OverdueFindingsAsync(now)
            + await WarrantiesAsync(now) + await ContractStepsAsync(now) + await TendersAsync(now);

        private async Task<int> GuaranteesAsync(DateTime now)
        {
            var sent = 0;
            foreach (var g in await _guarantees.GetAlertRowsAsync())
            {
                var settings = await _kit.SettingsAsync(g.BranchId);
                var alert = SupervisionRules.DueAlert(g.ExpiryDate, now, settings.GuaranteeFirstAlertDays, settings.GuaranteeSecondAlertDays, g.FirstAlertAt, g.SecondAlertAt);
                if (alert == SupervisionGuaranteeAlert.None) continue;
                var recipients = await _kit.FollowerOrHoldersAsync(g.FollowerUserId, g.BranchId, SupervisionPermissions.EditGuarantee);
                if (recipients.Count == 0) continue;

                var days = (g.ExpiryDate.Date - now.Date).Days;
                var when = days < 0 ? $"انتهى منذ {SupervisionRules.DaysText(-days)}" : days == 0 ? "ينتهي اليوم" : $"ينتهي بعد {SupervisionRules.DaysText(days)}";
                sent += await _kit.NotifyAsync(recipients, NotificationType.SupervisionGuaranteeExpiring,
                    days < 0 ? "انتهى تأمين ما زال محجوزاً" : "اقترب انتهاء تأمين",
                    $"{g.ProjectCode} — {g.ProjectName}: {g.Label} {when} ({g.ExpiryDate:yyyy/MM/dd}) — مدّده أو قرّر الإفراج عنه أو مصادرته", g.ProjectId, now);
                await _guarantees.MarkAlertsAsync(g.Id, g.FirstAlertAt ?? now, alert == SupervisionGuaranteeAlert.Second ? now : null);
            }
            return sent;
        }

        private async Task<int> StaleProjectsAsync(DateTime now)
        {
            var sent = 0;
            foreach (var p in await _projects.GetStaleRowsAsync())
            {
                if (p.NotifiedAt is DateTime notified && notified >= p.LastActivityAt) continue;   // نُبّه عن هذا الانقطاع
                var settings = await _kit.SettingsAsync(p.BranchId);
                if (!SupervisionRules.IsStale(SupervisionProjectStatus.Running, p.LastActivityAt, settings.StaleProjectDays, now)) continue;
                var recipients = await _kit.FollowerOrHoldersAsync(p.FollowerUserId, p.BranchId, SupervisionPermissions.EditProject);
                if (recipients.Count == 0) continue;

                sent += await _kit.NotifyAsync(recipients, NotificationType.SupervisionProjectStale, "مشروع إشراف بلا تحديث",
                    $"{p.Code} — {p.Name}: لا تحديث عليه منذ {SupervisionRules.DaysText((now.Date - p.LastActivityAt.Date).Days)} (آخر تحديث {p.LastActivityAt:yyyy/MM/dd}) — أدخل ما استجدّ في الموقع أو غيّر حالته",
                    p.ProjectId, now);
                await _projects.MarkStaleNotifiedAsync(p.ProjectId, now);
            }
            return sent;
        }
    }
}
