using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Findings;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Visits
{
    /// <summary>ما تتشاركه عمليات الزيارات: تطبيق الخطة، من يُدخل النتائج، والـ DTO بتفاصيله وتنبيهاته</summary>
    public class SupervisionVisitSupport
    {
        private readonly ISupervisionVisitService _visits;
        private readonly ISupervisionFindingService _findings;
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public SupervisionVisitSupport(ISupervisionVisitService visits, ISupervisionFindingService findings, ISupervisionDocumentService service,
            SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _visits = visits;
            _findings = findings;
            _service = service;
            _documents = documents;
            _kit = kit;
        }

        /// <summary>نوع الزيارة وموعدها ومن يخرج إليها. تاريخ الوثيقة يوم الموعد حتى تُدخل النتائج، ثم يوم الزيارة الفعلي</summary>
        public async Task ApplyPlanAsync(SupervisionVisitFormDto dto, SupervisionDocument document)
        {
            var visit = document.Visit!;
            var planned = SupervisionRules.Local(dto.PlannedAt);
            if (visit.PlannedAt != planned) visit.EntryReminderAt = null;
            visit.VisitType = (SupervisionVisitType)dto.VisitType;
            visit.PlannedAt = planned;
            SupervisionDocumentSupport.ApplyHeader(document, dto.Source, dto.PaperNumber, visit.VisitedAt ?? planned, dto.Summary);
            await SetStaffAsync(document, dto.People);
        }

        /// <summary>من خرج أو يخرج: واحد على الأقل؛ null = بلا تغيير</summary>
        public async Task SetStaffAsync(SupervisionDocument document, IReadOnlyList<SupervisionPersonFormDto>? people)
        {
            await _documents.SetPeopleAsync(document, people);
            if (document.Approvals.Count == 0) throw new InvalidOperationException("أضف من يخرج إلى الزيارة");
        }

        /// <summary>من يعدّل الزيارات، أو من اسمه عليها وله إدخال نتائج زياراته</summary>
        public static bool MayEnterResults(bool isMine, Viewer viewer) =>
            viewer.Has(SupervisionPermissions.EditVisit) || SupervisionDocumentRules.IsOwnVisit(SupervisionDocumentKind.FieldVisit, isMine, viewer);

        /// <summary>ملاحظة تُحذف ويربطها فحص في زيارة أخرى: الفحص يشير إليها فلا تُحذف</summary>
        public async Task EnsureNotCheckedElsewhereAsync(IReadOnlyCollection<SupervisionFinding> removed, int documentId)
        {
            if (removed.Count == 0) return;
            var used = await _findings.GetCheckedElsewhereAsync(removed.Select(f => f.Id).ToList(), documentId);
            if (used.Count > 0) throw new InvalidOperationException($"ملاحظات مرتبطة بفحوص زيارات أخرى: {string.Join("، ", used.Order())} — لا تُحذف");
        }

        // ════════════════════ الـ DTO ════════════════════

        private async Task CompleteAsync(SupervisionVisitDto dto, Viewer viewer, DateTime now)
        {
            var status = (SupervisionDocumentStatus)dto.Document.Status;
            var state = SupervisionVisitRules.StateOf(status, dto.EnteredAt, dto.PlannedAt, now);
            dto.VisitTypeName = SupervisionRules.Name((SupervisionVisitType)dto.VisitType);
            dto.State = (int)state;
            dto.StateName = SupervisionRules.Name(state);
            dto.ResultsOverdue = state == SupervisionVisitState.AwaitingResults
                && SupervisionVisitRules.ResultsOverdue(dto.PlannedAt, dto.Document.CreatedAt, (await _kit.SettingsAsync(dto.Document.BranchId)).VisitEntryDays, now);
            var active = status == SupervisionDocumentStatus.Draft && SupervisionRules.IsOpen((SupervisionProjectStatus)dto.Document.ProjectStatus)
                && SupervisionRules.InScope(viewer, dto.Document.BranchId);
            dto.CanEnterResults = active && MayEnterResults(dto.Document.IsMine, viewer);
            dto.CanCancel = active && dto.EnteredAt == null && viewer.Has(SupervisionPermissions.EditVisit);
        }

        /// <summary>صفوف القائمة بترتيبها: الرأس والموعد والحالة ومن خرج</summary>
        public async Task<List<SupervisionVisitDto>> ListAsync(IReadOnlyList<int> ids, Viewer viewer)
        {
            if (ids.Count == 0) return [];
            var now = DateTime.Now;
            var (headers, visits, people) = (await _service.GetDtosAsync(ids, viewer.Id), await _visits.GetDtosAsync(ids), await _service.GetPeopleAsync(ids));
            List<SupervisionVisitDto> items = [];
            foreach (var id in ids)
            {
                if (!headers.TryGetValue(id, out var header) || !visits.TryGetValue(id, out var visit)) continue;   // حُذفت بين القراءتين
                visit.Document = SupervisionDocumentSupport.Complete(header, viewer);
                visit.Document.People = people.GetValueOrDefault(id) ?? [];
                await CompleteAsync(visit, viewer, now);
                items.Add(visit);
            }
            return items;
        }

        public async Task<SupervisionVisitDto> DetailAsync(int id, Viewer viewer)
        {
            var now = DateTime.Now;
            var header = await _documents.HeaderAsync(id, viewer);
            var dto = (await _visits.GetDtosAsync([id])).GetValueOrDefault(id) ?? throw SupervisionDocumentSupport.NotFound(SupervisionDocumentKind.FieldVisit);
            dto.Document = header;
            await CompleteAsync(dto, viewer, now);

            var contractId = header.Contract!.Id;
            var at = dto.VisitedAt ?? dto.PlannedAt;
            dto.PreviousVisitAt = await _visits.GetPreviousAsync(contractId, id, at);
            dto.Checks = await _visits.GetChecksAsync(id);
            foreach (var check in dto.Checks) check.ResultName = SupervisionRules.Name((SupervisionCheckResult)check.Result);
            dto.Findings = await _findings.GetOpenedInAsync(id);
            dto.FollowUps = await _findings.GetFollowUpsOfVisitAsync(id);
            foreach (var followUp in dto.FollowUps) followUp.ResultName = SupervisionRules.Name((SupervisionFollowUpResult)followUp.Result);
            if (header.Status == (int)SupervisionDocumentStatus.Draft)
            {
                // ملاحظة فُتحت بعد وقت هذه الزيارة لا تُتابَع فيها (زيارة قديمة تُدخل متأخرة)
                var until = dto.VisitedAt ?? now;
                var followed = dto.FollowUps.Select(f => f.FindingId).ToHashSet();
                dto.PendingFindings = (await _findings.GetOpenAsync(contractId))
                    .Where(f => f.OpenedInDocumentId != id && f.OpenedAt <= until && !followed.Contains(f.Id)).ToList();
            }
            foreach (var finding in dto.Findings.Concat(dto.PendingFindings)) SupervisionFindingRules.Complete(finding, now);
            AddWarnings(dto);
            return dto;
        }

        private static void AddWarnings(SupervisionVisitDto dto)
        {
            if (dto.EnteredAt == null) return;
            var warnings = dto.Document.Warnings;
            if (dto.Checks.Count(c => c.Result == (int)SupervisionCheckResult.NonConforming && c.FindingId == null) is > 0 and var unlinked)
                warnings.Add($"فحوص غير مطابقة بلا ملاحظة تعالجها: {unlinked}");
            if (dto.PendingFindings.Count > 0)
                warnings.Add($"ملاحظات سابقة مفتوحة لم تُتابَع في هذه الزيارة: {string.Join("، ", dto.PendingFindings.Select(f => f.RefNumber))}");
        }
    }
}
