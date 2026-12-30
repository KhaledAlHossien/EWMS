using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.Penalties;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;

namespace Application.Features.EngineeringSupervision
{
    /// <summary>تنبيهات العقود: مواعيد خطواتها حتى بدء العمل، ومدتها، ونتائج زياراتها، وموعد زيارتها التالية، وملاحظاتها المتأخرة، ونهاية ضمانها</summary>
    public sealed partial class SupervisionAlerts
    {
        /// <summary>موعد الزيارة التالية يُذكَّر به قبله بيوم، ليُسجَّل من يخرج إليها</summary>
        private const int NextVisitNoticeDays = 1;
        /// <summary>نهاية الضمان يُذكَّر بها قبلها بشهر، لتُشكَّل لجنة الاستلام النهائي ويُكشف على الأعمال في موعده</summary>
        private const int WarrantyNoticeDays = 30;

        private async Task<int> ContractTimeAsync(DateTime now)
        {
            var sent = 0;
            foreach (var c in await _contracts.GetTimeRowsAsync())
            {
                var level = SupervisionRules.TimeAlert(c.CommencementDate, c.DurationDays, now);
                var end = SupervisionRules.PlannedEnd(c.CommencementDate, c.DurationDays)!.Value;
                if (level == SupervisionRules.TimeOver && SupervisionPenaltyRules.ReachedCap(end, now, c.JustifiedDays, c.DailyPenaltyPercent, c.PenaltyDoublesEveryDays, c.PenaltyCapPercent))
                    level = SupervisionRules.PenaltyCapped;
                if (level <= (c.LastAlert ?? 0)) continue;
                if (level == SupervisionRules.PenaltyCapped)
                {
                    sent += await PenaltyCappedAsync(c, end, now);
                    continue;
                }
                var recipients = await _kit.FollowerOrHoldersAsync(c.FollowerUserId, c.BranchId, SupervisionPermissions.EditContract);
                if (recipients.Count == 0) continue;

                var left = (end - now.Date).Days;
                var remaining = left == 0 ? "ينتهي اليوم" : $"بقي {SupervisionRules.DaysText(left)}";
                var (title, message) = level switch
                {
                    SupervisionRules.TimeOver => ("انتهت مدة عقد وأعماله جارية",
                        $"انتهت مدته في {end:yyyy/MM/dd} ولم يُسجَّل انتهاء أعماله — تابع الإنجاز، أو أرشف كتاب الانتهاء إن انتهت"),
                    SupervisionRules.TimeEnding => ("اقترب انتهاء مدة عقد", $"{remaining} (الإنجاز التعاقدي {end:yyyy/MM/dd})"),
                    _ => ($"انقضى {level}% من مدة عقد", $"{remaining} (الإنجاز التعاقدي {end:yyyy/MM/dd}) — قارن الإنجاز بالمدة المنقضية")
                };
                sent += await _kit.NotifyAsync(recipients, NotificationType.SupervisionContractTime, title,
                    $"{ContractLabel(c.ProjectCode, c.ProjectName, c.Number, c.Title)}: {message}", SupervisionKit.ContractNotice, c.ContractId, now);
                await _contracts.MarkTimeAlertAsync(c.ContractId, level);
            }
            return sent;
        }

        /// <summary>لمتابع المشروع ولمن يُعدّ الإنذارات معاً: القرار لهؤلاء ولو كان للمشروع متابع</summary>
        private async Task<int> PenaltyCappedAsync(SupervisionContractTimeRow c, DateTime end, DateTime now)
        {
            var recipients = (await _kit.FollowerOrHoldersAsync(c.FollowerUserId, c.BranchId, SupervisionPermissions.EditContract))
                .Union((await _kit.HoldersAsync(c.BranchId, SupervisionPermissions.CreateWarning)).Select(u => u.Id)).ToList();
            if (recipients.Count == 0) return 0;
            var sent = await _kit.NotifyAsync(recipients, NotificationType.SupervisionContractorWarning, "بلغت غرامة التأخير سقفها",
                $"{ContractLabel(c.ProjectCode, c.ProjectName, c.Number, c.Title)}: انتهت مدته في {end:yyyy/MM/dd} وبلغت غرامته {SupervisionChanges.Number(c.PenaltyCapPercent)}% وأعماله جارية — انظر في إنذار المقاول أو في فسخ العقد",
                SupervisionKit.ContractNotice, c.ContractId, now);
            await _contracts.MarkTimeAlertAsync(c.ContractId, SupervisionRules.PenaltyCapped);
            return sent;
        }

        private async Task<int> WarningDeadlinesAsync(DateTime now)
        {
            var sent = 0;
            foreach (var w in await _warnings.GetOverdueRowsAsync(now))
            {
                var recipients = await _kit.FollowerOrHoldersAsync(w.FollowerUserId, w.BranchId, SupervisionPermissions.CreateWarning);
                if (recipients.Count == 0) continue;
                sent += await _kit.NotifyAsync(recipients, NotificationType.SupervisionContractorWarning, "انتهت مهلة إنذار مقاول",
                    $"{ContractLabel(w.ProjectCode, w.ProjectName, w.ContractNumber, w.ContractTitle)}: الإنذار {w.Number} إلى {w.ContractorName} ({SupervisionRules.Name(w.Reason)}) انتهت مهلته في {w.Deadline:yyyy/MM/dd} — تحقّق من استجابته، وإلا فانظر في إنذار ثانٍ أو في فسخ العقد",
                    SupervisionKit.DocumentNotice, w.DocumentId, now);
                await _warnings.MarkDeadlineNotifiedAsync(w.DocumentId, now);
            }
            return sent;
        }

        /// <summary>من خرج إلى الزيارة أدرى بنتائجها؛ فإن لم يكن بينهم من يُدخلها فالمتابع</summary>
        private async Task<int> VisitResultsAsync(DateTime now)
        {
            var sent = 0;
            foreach (var v in await _visits.GetResultsDueRowsAsync())
            {
                var settings = await _kit.SettingsAsync(v.BranchId);
                if (!Visits.SupervisionVisitRules.ResultsOverdue(v.PlannedAt, v.CreatedAt, settings.VisitEntryDays, now)) continue;
                var recipients = await _kit.HoldersAmongAsync(v.StaffIds, v.BranchId, SupervisionPermissions.EnterVisitResults, SupervisionPermissions.EditVisit);
                if (recipients.Count == 0) recipients = await _kit.FollowerOrHoldersAsync(v.FollowerUserId, v.BranchId, SupervisionPermissions.EditVisit);
                if (recipients.Count == 0) continue;

                sent += await _kit.NotifyAsync(recipients, NotificationType.SupervisionVisitResultsDue, "زيارة ميدانية لم تُدخل نتائجها",
                    $"{v.ProjectCode} — {v.ProjectName}: الزيارة {v.Number} كان موعدها {v.PlannedAt:yyyy/MM/dd HH:mm} — أدخل نتائجها، أو ألغها إن لم تتم",
                    SupervisionKit.VisitNotice, v.DocumentId, now);
                await _visits.MarkResultsRemindedAsync(v.DocumentId, now);
            }
            return sent;
        }

        private async Task<int> NextVisitsAsync(DateTime now)
        {
            var sent = 0;
            foreach (var v in await _visits.GetNextVisitRowsAsync(now.Date.AddDays(NextVisitNoticeDays)))
            {
                var recipients = await _kit.FollowerOrHoldersAsync(v.FollowerUserId, v.BranchId, SupervisionPermissions.EditVisit);
                if (recipients.Count == 0) continue;
                sent += await _kit.NotifyAsync(recipients, NotificationType.SupervisionNextVisitDue,
                    v.NextVisitDate.Date < now.Date ? "فات موعد الزيارة التالية" : "حان موعد الزيارة التالية",
                    $"{ContractLabel(v.ProjectCode, v.ProjectName, v.ContractNumber, v.ContractTitle)}: حددت الزيارة {v.Number} موعد التالية في {v.NextVisitDate:yyyy/MM/dd} — سجّلها ومن يخرج إليها",
                    SupervisionKit.ContractNotice, v.ContractId, now);
                await _visits.MarkNextVisitRemindedAsync(v.DocumentId, now);
            }
            return sent;
        }

        /// <summary>إشعار واحد لكل عقد بمراجع ملاحظاته</summary>
        private async Task<int> OverdueFindingsAsync(DateTime now)
        {
            const int shown = 10;
            var sent = 0;
            foreach (var group in (await _findings.GetOverdueRowsAsync(now)).GroupBy(f => f.ContractId))
            {
                var first = group.First();
                var recipients = await _kit.FollowerOrHoldersAsync(first.FollowerUserId, first.BranchId, SupervisionPermissions.EditVisit);
                if (recipients.Count == 0) continue;
                var references = group.OrderBy(f => f.RefNumber).Select(f => f.RefNumber).ToList();
                sent += await _kit.NotifyAsync(recipients, NotificationType.SupervisionFindingsOverdue, "ملاحظات ميدانية فات موعد معالجتها",
                    $"{ContractLabel(first.ProjectCode, first.ProjectName, first.ContractNumber, first.ContractTitle)}: {references.Count} ملاحظة ({string.Join("، ", references.Take(shown))}{(references.Count > shown ? "، …" : string.Empty)}) — تحقق من معالجتها في زيارة",
                    SupervisionKit.ContractNotice, first.ContractId, now);
                await _findings.MarkOverdueNotifiedAsync(group.Select(f => f.Id).ToList(), now);
            }
            return sent;
        }

        private async Task<int> WarrantiesAsync(DateTime now)
        {
            var sent = 0;
            foreach (var c in await _contracts.GetWarrantyRowsAsync(now.Date.AddDays(WarrantyNoticeDays)))
            {
                var recipients = await _kit.FollowerOrHoldersAsync(c.FollowerUserId, c.BranchId, SupervisionPermissions.CreateAcceptance);
                if (recipients.Count == 0) continue;
                var left = (c.WarrantyEnd.Date - now.Date).Days;
                var when = left < 0 ? $"انتهت مدة ضمانه منذ {SupervisionRules.DaysText(-left)}"
                    : left == 0 ? "تنتهي مدة ضمانه اليوم" : $"تنتهي مدة ضمانه بعد {SupervisionRules.DaysText(left)}";
                sent += await _kit.NotifyAsync(recipients, NotificationType.SupervisionWarrantyEnding, left < 0 ? "انتهى ضمان عقد" : "اقتربت نهاية ضمان عقد",
                    $"{ContractLabel(c.ProjectCode, c.ProjectName, c.Number, c.Title)}: {when} ({c.WarrantyEnd:yyyy/MM/dd}) — تُشكَّل لجنة استلامه النهائي",
                    SupervisionKit.ContractNotice, c.ContractId, now);
                await _contracts.MarkWarrantyAlertAsync(c.ContractId, now);
            }
            return sent;
        }

        /// <summary>لصاحب الخطوة ولمتابع المشروع؛ وبدء المقاول للمتابع وحده: لا خطوة له في النظام غير زيارة تثبته</summary>
        private async Task<int> ContractStepsAsync(DateTime now)
        {
            var sent = 0;
            foreach (var c in await _contracts.GetStepRowsAsync())
            {
                var deadline = SupervisionContractStepRules.Deadline(c, await _kit.SettingsAsync(c.BranchId));
                if (!SupervisionContractStepRules.IsNoticeDue(deadline, c.StatusSince, now)) continue;
                var late = deadline < now.Date;
                var limit = $"مهلة الخطوة حتى {deadline:yyyy/MM/dd} ({SupervisionContractStepRules.Left(deadline, now)})";
                var (title, message, permission) = c.Status switch
                {
                    SupervisionContractStatus.Running => ("لم يظهر بدء المقاول بالعمل",
                        $"{SupervisionContractStepRules.StartProblem(c.CommencementDate ?? c.StatusSince)}. {limit} — سجّل زيارة تثبت ما في الموقع", (string?)null),
                    SupervisionContractStatus.AwaitingCertification => (late ? "تأخر تصديق عقد" : "اقترب موعد تصديق عقد",
                        $"وُقّع في {c.ContractDate:yyyy/MM/dd} وينتظر التصديق. {limit}", SupervisionPermissions.SignContract),
                    SupervisionContractStatus.AwaitingCommencement => (late ? "تأخر أمر مباشرة عقد" : "اقترب موعد أمر مباشرة عقد",
                        $"صُدّق في {c.CertifiedDate:yyyy/MM/dd} وينتظر أمر المباشرة. {limit}", SupervisionPermissions.CreateDocument),
                    _ => (late ? "تأخر توقيع عقد" : "اقترب موعد توقيع عقد", $"قيد الإعداد منذ {c.StatusSince:yyyy/MM/dd}. {limit}", SupervisionPermissions.SignContract)
                };
                var recipients = await _kit.FollowerOrHoldersAsync(c.FollowerUserId, c.BranchId, SupervisionPermissions.EditContract);
                if (permission != null) recipients = [.. recipients, .. (await _kit.HoldersAsync(c.BranchId, permission)).Select(u => u.Id)];
                if (recipients.Count == 0) continue;
                sent += await _kit.NotifyAsync(recipients, NotificationType.SupervisionContractStep, title,
                    $"{ContractLabel(c.ProjectCode, c.ProjectName, c.Number, c.Title)}: {message}", SupervisionKit.ContractNotice, c.ContractId, now);
                await _contracts.MarkStepAlertAsync(c.ContractId, now);
            }
            return sent;
        }

        private static string ContractLabel(string projectCode, string projectName, string? number, string title) =>
            $"{projectCode} — {projectName}، العقد {(number == null ? $"«{title}»" : $"رقم {number} — {title}")}";
    }
}
