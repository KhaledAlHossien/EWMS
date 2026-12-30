using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Dashboards;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Indicators
{
    /// <summary>يجمع بيانات المؤشرات لفترة وسابقتها ضمن حدّ المستخدم: لصفحة المؤشرات وتقريرها بحساب واحد</summary>
    public class SupervisionIndicatorSupport
    {
        private readonly ISupervisionIndicatorService _service;
        private readonly SupervisionWaitingSupport _waiting;
        private readonly SupervisionDashboardSupport _dashboard;
        private readonly SupervisionKit _kit;

        public SupervisionIndicatorSupport(ISupervisionIndicatorService service, SupervisionWaitingSupport waiting, SupervisionDashboardSupport dashboard, SupervisionKit kit)
        {
            _service = service;
            _waiting = waiting;
            _dashboard = dashboard;
            _kit = kit;
        }

        public async Task<SupervisionIndicatorsDto> BuildAsync(SupervisionIndicatorFilterDto filter, Viewer viewer)
        {
            var now = DateTime.Now;
            var month = SupervisionPeriod.CurrentMonth(now);
            var period = new SupervisionPeriod(filter.From?.Date ?? month.From, filter.To?.Date ?? month.To);
            var previous = period.Previous();
            var limit = SupervisionDashboardSupport.Limit(viewer, filter.BranchId);
            var scope = new SupervisionIndicatorScope(limit, filter.ProjectId, (SupervisionTenderPath?)filter.Path, filter.ContractorId, SupervisionRules.Clean(filter.RequestingParty),
                previous.From, period.Until);
            var (withEstimates, withSecrets) = (viewer.Has(SupervisionPermissions.ViewEstimatedPrices), viewer.Has(SupervisionPermissions.ViewTenderSecretValue));
            var narrowed = scope.Path != null || scope.ContractorId != null || scope.RequestingParty != null;
            // تنبيه الكفالة القريبة بمدته في إعدادات الفرع، ولكل الفروع بالقيمة الافتراضية
            var expiringDays = (limit is int branch ? await _kit.SettingsAsync(branch) : SupervisionRules.DefaultSettings(0)).GuaranteeFirstAlertDays;

            var data = new SupervisionIndicatorData
            {
                Period = period,
                Previous = previous,
                Tenders = await _service.GetTendersAsync(scope),
                Bids = await _service.GetBidsAsync(scope),
                Awards = await _service.GetAwardsAsync(scope),
                Contracts = await _service.GetContractsAsync(scope, withEstimates, withSecrets),
                GuaranteeDecisions = await _service.GetGuaranteeDecisionsAsync(scope),
                HeldGuarantees = await _service.GetHeldGuaranteesAsync(scope, now.Date.AddDays(expiringDays)),
                Penalties = await _service.GetPenaltiesAsync(scope),
                Changes = await _service.GetChangesAsync(scope),
                Warnings = await _service.GetWarningsAsync(scope),
                ChangedContracts = await _service.GetChangedContractsAsync(scope),
                Documents = await _service.GetDocumentsAsync(scope, period.From.Date),
                Complaints = await _service.GetComplaintsAsync(scope),
                Returns = await _service.GetReturnsAsync(scope, period.From.Date, period.Until),
                PreviousReturns = await _service.GetReturnsAsync(scope, previous.From.Date, previous.Until),
                WithEstimates = withEstimates,
                WithSecrets = withSecrets,
                Contractors = narrowed || scope.ProjectId != null ? null : await _service.GetContractorsAsync(),
                NewContractors = narrowed || scope.ProjectId != null ? [] : await _service.GetNewContractorsAsync(scope.From, scope.Until),
                Late = narrowed ? null : await _waiting.LateAsync(await _waiting.AllAsync(limit, scope.ProjectId, now), now)
            };
            return new SupervisionIndicatorsDto
            {
                From = period.From,
                To = period.To,
                PreviousFrom = previous.From,
                PreviousTo = previous.To,
                BranchId = limit,
                BranchName = await _dashboard.BranchNameAsync(limit),
                Sections = SupervisionIndicatorRules.Build(data)
            };
        }
    }
}
