using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Dashboards
{
    /// <summary>قائمة المعاملات المنتظرة: للوحة التعاقد وصفحتها ولتقرير المتعثر ومؤشره، بحساب واحد</summary>
    public class SupervisionWaitingSupport
    {
        /// <summary>أقصى الأسماء المعروضة لكل سطر؛ والعدد الكامل في ResponsibleTotal</summary>
        private const int MaxNames = 5;

        private readonly ISupervisionDashboardService _service;
        private readonly SupervisionKit _kit;
        private readonly Dictionary<(int, string), List<(int Id, string Name)>> _holders = [];

        public SupervisionWaitingSupport(ISupervisionDashboardService service, SupervisionKit kit)
        {
            _service = service;
            _kit = kit;
        }

        /// <summary>كل ما ينتظر، الأقدم أولاً. مشروع معلّق لا تُعدّ معاملاته متعثرة</summary>
        public async Task<List<SupervisionWaiting>> AllAsync(int? branchId, int? projectId, DateTime now) =>
            Build(await _service.GetOpenTendersAsync(branchId, projectId), await _service.GetTenderPapersAsync(branchId, projectId),
                await _service.GetPendingComplaintsAsync(branchId, projectId), await _service.GetContractsBeforeCommencementAsync(branchId, projectId),
                await _service.GetPendingDocumentsAsync(branchId, projectId), await _service.GetSignaturesAsync(branchId, projectId), now);

        public static List<SupervisionWaiting> Build(IReadOnlyCollection<SupervisionTenderStageRow> tenders, IReadOnlyCollection<SupervisionTenderPaperRow> tenderPapers,
            IReadOnlyDictionary<int, DateTime> complaints, IReadOnlyCollection<SupervisionContractStageRow> contracts, IReadOnlyCollection<SupervisionWaitingDocumentRow> documents,
            IReadOnlyCollection<SupervisionWaitingSignatureRow> signatureRows, DateTime now)
        {
            const SupervisionProjectStatus running = SupervisionProjectStatus.Running;
            var papers = tenderPapers.ToLookup(p => p.TenderId);
            var signatures = signatureRows.ToLookup(s => s.DocumentId);
            var contracted = contracts.Where(c => c.TenderId != null).Select(c => c.TenderId!.Value).ToHashSet();
            return tenders.Where(t => t.ProjectStatus == running)
                .Select(t => SupervisionWaitingRules.Of(t, [.. papers[t.Id]], signatures, complaints.TryGetValue(t.Id, out var filed) ? filed : null, contracted.Contains(t.Id), now))
                .Concat(contracts.Where(c => c.ProjectStatus == running).Select(SupervisionWaitingRules.Of))
                .Concat(documents.Where(d => d.ProjectStatus is null or running).Select(d => SupervisionWaitingRules.Of(d, signatures)))
                .OfType<SupervisionWaiting>()
                .OrderBy(w => w.Since).ThenBy(w => w.EntityType).ThenBy(w => w.EntityId)
                .ToList();
        }

        public async Task<int> TargetAsync(int branchId) => (await _kit.SettingsAsync(branchId)).StepTargetDays;

        /// <summary>المتأخرة منها عن مهلة الخطوة في إعدادات فرعها</summary>
        public async Task<List<SupervisionWaiting>> LateAsync(IReadOnlyCollection<SupervisionWaiting> waiting, DateTime now)
        {
            Dictionary<int, int> targets = [];
            foreach (var branch in waiting.Select(w => w.BranchId).Distinct()) targets[branch] = await TargetAsync(branch);
            return waiting.Where(w => SupervisionWaitingRules.IsLate(SupervisionWaitingRules.Days(w.Since, now), targets[w.BranchId])).ToList();
        }

        /// <summary>الأسطر المعروضة بأسماء أصحابها ومهلها: للصفحة وحدها، فلا يُسأل عن أصحاب الصلاحيات لكل السجلات</summary>
        public async Task<List<SupervisionWaitingDto>> CompleteAsync(IReadOnlyCollection<SupervisionWaiting> waiting, DateTime now)
        {
            var branches = await _service.GetBranchNamesAsync(waiting.Select(w => w.BranchId).Distinct().ToList());
            List<SupervisionWaitingDto> items = [];
            foreach (var w in waiting)
            {
                var responsible = await ResponsibleAsync(w);
                var (days, target) = (SupervisionWaitingRules.Days(w.Since, now), await TargetAsync(w.BranchId));
                items.Add(new SupervisionWaitingDto
                {
                    EntityType = (int)w.EntityType,
                    EntityId = w.EntityId,
                    Number = w.Number,
                    Title = w.Title,
                    BranchId = w.BranchId,
                    BranchName = branches.GetValueOrDefault(w.BranchId) ?? string.Empty,
                    ProjectId = w.ProjectId,
                    ProjectCode = w.ProjectCode,
                    ProjectName = w.ProjectName,
                    TenderId = w.TenderId,
                    ContractId = w.ContractId,
                    ContractorName = w.ContractorName,
                    DocumentId = w.DocumentId,
                    DocumentKind = (int?)w.DocumentKind,
                    DocumentKindName = w.DocumentKind is { } kind ? SupervisionRules.Name(kind) : null,
                    DocumentNumber = w.DocumentNumber,
                    Step = (int)w.Step,
                    StepName = SupervisionRules.Name(w.Step),
                    Since = w.Since,
                    Days = days,
                    TargetDays = target,
                    IsLate = SupervisionWaitingRules.IsLate(days, target),
                    Responsible = responsible.Take(MaxNames).ToList(),
                    ResponsibleTotal = responsible.Count
                });
            }
            return items;
        }

        private async Task<List<SupervisionResponsibleDto>> ResponsibleAsync(SupervisionWaiting waiting)
        {
            List<SupervisionResponsibleDto> people = [];
            foreach (var party in waiting.Parties)
            {
                if (party.UserId is int id) people.Add(new(id, party.UserName ?? string.Empty, party.Capacity));
                else if (party.Permission is string permission)
                    people.AddRange((await HoldersAsync(waiting.BranchId, permission)).Select(h => new SupervisionResponsibleDto(h.Id, h.Name, party.Capacity)));
            }
            return people.DistinctBy(p => (p.UserId, p.Capacity)).ToList();
        }

        private async Task<List<(int Id, string Name)>> HoldersAsync(int branchId, string permission)
        {
            if (!_holders.TryGetValue((branchId, permission), out var holders))
                _holders[(branchId, permission)] = holders = (await _kit.HoldersAsync(branchId, permission)).Select(u => (u.Id, u.FullName)).OrderBy(u => u.FullName).ToList();
            return holders;
        }
    }
}
