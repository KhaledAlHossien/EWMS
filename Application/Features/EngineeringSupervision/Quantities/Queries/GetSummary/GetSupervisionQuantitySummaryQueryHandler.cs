using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Queries.GetSummary
{
    /// <summary>المنفَّذ والباقي من كل بند في العقد، من محاضره المؤرشفة</summary>
    public class GetSupervisionQuantitySummaryQueryHandler : IRequestHandler<GetSupervisionQuantitySummaryQuery, SupervisionQuantitySummaryDto>
    {
        private readonly ISupervisionQuantityService _service;
        private readonly ISupervisionContractService _contracts;
        private readonly SupervisionContractSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionQuantitySummaryQueryHandler(ISupervisionQuantityService service, ISupervisionContractService contracts,
            SupervisionContractSupport support, SupervisionKit kit)
        {
            _service = service;
            _contracts = contracts;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionQuantitySummaryDto> Handle(GetSupervisionQuantitySummaryQuery request, CancellationToken ct)
        {
            var contract = await _support.LoadAsync(request.ContractId, await _kit.ViewerAsync());
            var items = await _contracts.GetItemsAsync(contract.Id);
            var totals = SupervisionQuantityRules.Totals(await _service.GetMeasuredAsync(contract.Id));
            var (percent, value) = SupervisionQuantityRules.Progress(totals, items);
            var reports = await _service.GetPeriodsAsync(contract.Id);
            var last = reports.LastOrDefault();
            return new SupervisionQuantitySummaryDto
            {
                ContractId = contract.Id,
                ContractNumber = contract.Number,
                ContractTitle = contract.Title,
                ContractorName = contract.Contractor.Name,
                Currency = (int)contract.Currency,
                CurrencyName = SupervisionRules.Name(contract.Currency),
                ItemsValue = items.Sum(i => SupervisionRules.LineTotal(i.CurrentQuantity, i.UnitPrice)),
                MeasuredPercent = percent,
                ExecutedValue = value,
                ReportsCount = reports.Count,
                LastReportId = last?.DocumentId,
                LastReportNumber = last?.Number,
                LastPeriodTo = last?.PeriodTo,
                HasFinalReport = reports.Any(r => r.IsFinal),
                Items = items.Select(i => Item(i, totals.GetValueOrDefault(i.Id))).ToList()
            };
        }

        private static SupervisionQuantitySummaryItemDto Item(SupervisionContractItemDto item, decimal executed) => new()
        {
            ContractItemId = item.Id,
            Code = item.Code,
            Description = item.Description,
            Unit = item.Unit,
            ContractQuantity = item.CurrentQuantity,
            UnitPrice = item.UnitPrice,
            ExecutedQuantity = executed,
            RemainingQuantity = Math.Max(0, item.CurrentQuantity - executed),
            OverrunQuantity = Math.Max(0, executed - item.CurrentQuantity),
            ExecutedPercent = item.CurrentQuantity > 0 ? Math.Round(executed / item.CurrentQuantity * 100m, 2, MidpointRounding.AwayFromZero) : 0,
            ExecutedValue = SupervisionRules.LineTotal(executed, item.UnitPrice)
        };
    }
}
