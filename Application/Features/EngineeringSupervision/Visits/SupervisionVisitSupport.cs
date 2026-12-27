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
    /// <summary>
    /// ما تتشاركه عمليات الزيارات: تطبيق الخطة، من يُدخل النتائج، قوائم الفحوص والملاحظات والمتابعات (ولتقرير لجنة الجودة مثلها)،
    /// والـ DTO بتفاصيله وتنبيهاته
    /// </summary>
    public class SupervisionVisitSupport
    {
        private readonly ISupervisionVisitService _visits;
        private readonly ISupervisionFindingService _findings;
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionContractService _contracts;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public SupervisionVisitSupport(ISupervisionVisitService visits, ISupervisionFindingService findings, ISupervisionDocumentService service,
            ISupervisionContractService contracts, SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _visits = visits;
            _findings = findings;
            _service = service;
            _contracts = contracts;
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

        // ════════════════════ الفحوص والملاحظات والمتابعات ════════════════════

        /// <summary>يطبّق القوائم على سجلات العقد (قائمة null = بلا تغيير)، ويحفظها المعالج مع وثيقته</summary>
        public async Task<SupervisionVisitResultsWriter> WriteListsAsync(SupervisionDocument document, IReadOnlyList<SupervisionVisitFindingFormDto>? findings,
            IReadOnlyList<SupervisionVisitFollowUpFormDto>? followUps, IReadOnlyList<SupervisionVisitCheckFormDto>? checks, DateTime now)
        {
            var contractId = document.ContractId!.Value;
            if (document.Id != 0) await _visits.LoadChecksAsync(document.Visit!);
            var usesItems = findings?.Any(f => f.ContractItemId is > 0) == true || checks?.Any(c => c.ContractItemId is > 0) == true;
            HashSet<int> itemIds = usesItems ? (await _contracts.GetItemsAsync(contractId)).Select(i => i.Id).ToHashSet() : [];
            var writer = new SupervisionVisitResultsWriter(document, await _findings.GetForContractAsync(contractId), itemIds, now);
            var saved = findings == null ? null : writer.SaveFindings(findings);
            if (followUps != null) writer.SaveFollowUps(followUps);
            if (checks != null) writer.SaveChecks(checks, saved);
            writer.EnsureOrder();
            writer.Refresh();
            await EnsureNotCheckedElsewhereAsync(writer.Removed, document.Id);
            return writer;
        }

        /// <summary>
        /// يحذف وثيقة سُجّلت خطأً وما فتحته من ملاحظات ما لم تتابعها وثيقة أخرى؛ وما تابعته من ملاحظات سابقة يُرفع ويعود حالها كما كان
        /// </summary>
        /// <returns>«وملاحظاتها: 4، 5» للسجل، أو null</returns>
        public async Task<string?> DeleteAsync(SupervisionDocument document, DateTime now)
        {
            var findings = await _findings.GetForContractAsync(document.ContractId!.Value);
            var opened = findings.Where(f => f.OpenedInDocumentId == document.Id).ToList();
            opened.ForEach(SupervisionVisitResultsWriter.EnsureNotFollowed);
            await EnsureNotCheckedElsewhereAsync(opened, document.Id);
            foreach (var finding in findings.Except(opened))
                if (finding.FollowUps.RemoveAll(f => f.DocumentId == document.Id) > 0) SupervisionFindingRules.Refresh(finding, now);
            await _visits.LoadChecksAsync(document.Visit!);
            await _visits.DeleteAsync(document, opened);
            return opened.Count > 0 ? $"وملاحظاتها: {string.Join("، ", opened.Select(f => f.RefNumber).Order())}" : null;
        }

        /// <summary>ملاحظة تُحذف ويربطها فحص في زيارة أخرى: الفحص يشير إليها فلا تُحذف</summary>
        private async Task EnsureNotCheckedElsewhereAsync(IReadOnlyCollection<SupervisionFinding> removed, int documentId)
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
            (dto.Checks, dto.Findings, dto.FollowUps, dto.PendingFindings) = await ListsAsync(header, dto.VisitedAt ?? now, now);
            if (dto.EnteredAt != null) AddListWarnings(header.Warnings, dto.Checks, dto.PendingFindings, "هذه الزيارة");
            return dto;
        }

        /// <summary>قوائم زيارة أو تقرير جودة بأسمائها، وما لم تتابعه من ملاحظات العقد المفتوحة (لوثيقة تُعدَّل)</summary>
        /// <param name="until">ملاحظة فُتحت بعد هذا الوقت لا تُتابَع فيها (زيارة قديمة تُدخل متأخرة)</param>
        public async Task<(List<SupervisionVisitCheckDto> Checks, List<SupervisionFindingDto> Findings, List<SupervisionFindingFollowUpDto> FollowUps,
            List<SupervisionFindingDto> Pending)> ListsAsync(SupervisionDocumentDto header, DateTime until, DateTime now)
        {
            var checks = await _visits.GetChecksAsync(header.Id);
            var quality = header.Kind == (int)SupervisionDocumentKind.QualityReport;
            foreach (var check in checks) check.ResultName = SupervisionRules.Name((SupervisionCheckResult)check.Result, quality);
            var findings = await _findings.GetOpenedInAsync(header.Id);
            var followUps = await _findings.GetFollowUpsOfVisitAsync(header.Id);
            foreach (var followUp in followUps) followUp.ResultName = SupervisionRules.Name((SupervisionFollowUpResult)followUp.Result);
            List<SupervisionFindingDto> pending = [];
            if (SupervisionDocumentRules.IsEditable((SupervisionDocumentStatus)header.Status))
            {
                var followed = followUps.Select(f => f.FindingId).ToHashSet();
                pending = (await _findings.GetOpenAsync(header.Contract!.Id))
                    .Where(f => f.OpenedInDocumentId != header.Id && f.OpenedAt <= until && !followed.Contains(f.Id)).ToList();
            }
            foreach (var finding in findings.Concat(pending)) SupervisionFindingRules.Complete(finding, now);
            return (checks, findings, followUps, pending);
        }

        /// <param name="place">«هذه الزيارة» أو «هذا التقرير»</param>
        public static void AddListWarnings(List<string> warnings, List<SupervisionVisitCheckDto> checks, List<SupervisionFindingDto> pending, string place)
        {
            if (checks.Count(c => SupervisionVisitRules.IsNonConforming((SupervisionCheckResult)c.Result) && c.FindingId == null) is > 0 and var unlinked)
                warnings.Add($"فحوص غير مطابقة بلا ملاحظة تعالجها: {unlinked}");
            if (pending.Count > 0)
                warnings.Add($"ملاحظات سابقة مفتوحة لم تُتابَع في {place}: {string.Join("، ", pending.Select(f => f.RefNumber))}");
        }
    }
}
