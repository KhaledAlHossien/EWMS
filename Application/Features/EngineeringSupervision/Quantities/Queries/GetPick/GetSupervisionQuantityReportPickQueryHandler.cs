using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.PriceMatches;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Queries.GetPick
{
    /// <summary>محاضر حصر العقد المؤرشفة، الأحدث أولاً: لنموذج مطابقة الكشوف (وله الافتراضي منها) ونموذج مطابقة المواد</summary>
    public class GetSupervisionQuantityReportPickQueryHandler : IRequestHandler<GetSupervisionQuantityReportPickQuery, List<SupervisionDocumentPickDto>>
    {
        private readonly ISupervisionQuantityService _service;
        private readonly SupervisionContractSupport _contracts;
        private readonly SupervisionKit _kit;

        public GetSupervisionQuantityReportPickQueryHandler(ISupervisionQuantityService service, SupervisionContractSupport contracts, SupervisionKit kit)
        {
            _service = service;
            _contracts = contracts;
            _kit = kit;
        }

        public async Task<List<SupervisionDocumentPickDto>> Handle(GetSupervisionQuantityReportPickQuery request, CancellationToken ct)
        {
            var contract = await _contracts.LoadAsync(request.ContractId, await _kit.ViewerAsync());
            var archived = await _service.GetPeriodsAsync(contract.Id);
            if (archived.Count == 0) return [];
            var latest = SupervisionPriceMatchRules.Latest(archived);
            return archived.AsEnumerable().Reverse().Select(r => new SupervisionDocumentPickDto
            {
                Id = r.DocumentId,
                Number = r.Number,
                Kind = (int)r.Kind,
                KindName = SupervisionRules.Name(r.Kind),
                DocumentDate = r.DocumentDate,
                Status = (int)SupervisionDocumentStatus.Archived,
                StatusName = SupervisionRules.Name(SupervisionDocumentStatus.Archived),
                PeriodFrom = r.PeriodFrom,
                PeriodTo = r.PeriodTo,
                IsFinal = r.IsFinal,
                IsDefault = r.DocumentId == latest.DocumentId
            }).ToList();
        }
    }
}
