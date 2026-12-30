using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Changes;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Dashboards.Queries.GetContracting
{
    public class GetSupervisionContractingDashboardQueryHandler : IRequestHandler<GetSupervisionContractingDashboardQuery, SupervisionContractingDashboardDto>
    {
        private const int DefaultDays = 30, MaxStalled = 10, MaxDeadlines = 50, MaxLimits = 50;

        private readonly ISupervisionDashboardService _service;
        private readonly ISupervisionWarningService _warnings;
        private readonly SupervisionDashboardSupport _support;
        private readonly SupervisionWaitingSupport _waiting;
        private readonly SupervisionKit _kit;

        public GetSupervisionContractingDashboardQueryHandler(ISupervisionDashboardService service, ISupervisionWarningService warnings, SupervisionDashboardSupport support,
            SupervisionWaitingSupport waiting, SupervisionKit kit)
        {
            _service = service;
            _warnings = warnings;
            _support = support;
            _waiting = waiting;
            _kit = kit;
        }

        public async Task<SupervisionContractingDashboardDto> Handle(GetSupervisionContractingDashboardQuery request, CancellationToken ct)
        {
            var limit = SupervisionDashboardSupport.Limit(await _kit.ViewerAsync(), request.BranchId);
            var (now, horizon) = (DateTime.Now, request.Days ?? DefaultDays);

            var tenders = await _service.GetOpenTendersAsync(limit, null);
            var contracts = await _service.GetContractsBeforeCommencementAsync(limit, null);
            var waiting = SupervisionWaitingSupport.Build(tenders, await _service.GetTenderPapersAsync(limit, null), await _service.GetPendingComplaintsAsync(limit, null),
                contracts, await _service.GetPendingDocumentsAsync(limit, null), await _service.GetSignaturesAsync(limit, null), now);
            var late = await _waiting.LateAsync(waiting, now);
            var lateSteps = late.GroupBy(w => w.Step).ToDictionary(g => g.Key, g => g.Count());
            var guarantees = await _service.GetHeldGuaranteesAsync(limit, now.Date.AddDays(horizon));
            var warnings = await _warnings.GetDeadlinesAsync(limit, now.Date.AddDays(-SupervisionDeadlineRules.PassedWarningDays), now.Date.AddDays(horizon));
            var deadlines = SupervisionDeadlineRules.Build(tenders, await _service.GetOpeningCommitteesAsync(limit), guarantees, warnings, now, horizon);
            var limits = SupervisionChangeRules.NearLimit(await _service.GetChangedContractsAsync(limit));

            return new SupervisionContractingDashboardDto
            {
                BranchId = limit,
                BranchName = await _support.BranchNameAsync(limit),
                AsOf = now,
                HorizonDays = horizon,
                Tenders = Enum.GetValues<SupervisionTenderStatus>().Where(s => !SupervisionTenderRules.IsClosed(s))
                    .Select(s => new SupervisionStageCountDto((int)s, SupervisionRules.Name(s), tenders.Count(t => t.Status == s))).ToList(),
                TendersTotal = tenders.Count,
                Contracts = new[] { SupervisionContractStatus.Preparing, SupervisionContractStatus.AwaitingCertification, SupervisionContractStatus.AwaitingCommencement }
                    .Select(s => new SupervisionStageCountDto((int)s, SupervisionRules.Name(s), contracts.Count(c => c.Status == s))).ToList(),
                ContractsTotal = contracts.Count,
                WaitingTotal = waiting.Count,
                LateTotal = late.Count,
                WaitingSteps = waiting.GroupBy(w => w.Step).OrderBy(g => SupervisionWaitingRules.Order(g.Key))
                    .Select(g => new SupervisionWaitingStepDto((int)g.Key, SupervisionRules.Name(g.Key), g.Count(), lateSteps.GetValueOrDefault(g.Key))).ToList(),
                Stalled = await _waiting.CompleteAsync(late.Take(MaxStalled).ToList(), now),
                // لكل منهما حدّه: كثرة ما فات لا تُخفي ما اقترب
                Deadlines = [.. deadlines.Where(d => d.IsOverdue).Take(MaxDeadlines), .. deadlines.Where(d => !d.IsOverdue).Take(MaxDeadlines)],
                DeadlinesTotal = deadlines.Count,
                OverdueDeadlines = deadlines.Count(d => d.IsOverdue),
                ChangeLimits = limits.Take(MaxLimits).ToList(),
                ChangeLimitsTotal = limits.Count,
                Guarantees = SupervisionDeadlineRules.Summary(guarantees, now, horizon)
            };
        }
    }
}
