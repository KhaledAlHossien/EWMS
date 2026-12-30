using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Queries.GetFormData
{
    /// <summary>لمن يكتب الأوامر ولو لم يملك عرض العقود وجدول الكميات</summary>
    public class GetSupervisionChangeFormDataQueryHandler : IRequestHandler<GetSupervisionChangeFormDataQuery, SupervisionChangeFormDataDto>
    {
        private readonly ISupervisionContractService _contracts;
        private readonly ISupervisionBoqService _boqs;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public GetSupervisionChangeFormDataQueryHandler(ISupervisionContractService contracts, ISupervisionBoqService boqs, SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _contracts = contracts;
            _boqs = boqs;
            _documents = documents;
            _kit = kit;
        }

        public async Task<SupervisionChangeFormDataDto> Handle(GetSupervisionChangeFormDataQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _documents.ContractForAsync(SupervisionDocumentKind.ChangeOrder, request.ContractId, viewer);
            var items = await _contracts.GetItemsAsync(contract.Id);
            foreach (var item in items) item.Total = SupervisionRules.LineTotal(item.CurrentQuantity, item.UnitPrice);
            var onlyDays = SupervisionChangeRules.TakesOnlyJustifiedDays(contract.Status);
            var dto = new SupervisionChangeFormDataDto
            {
                ContractId = contract.Id,
                Number = contract.Number,
                Title = contract.Title,
                Currency = (int)contract.Currency,
                CurrencyName = SupervisionRules.Name(contract.Currency),
                Value = contract.Value,
                CurrentValue = contract.CurrentValue,
                DurationDays = contract.DurationDays,
                CurrentDurationDays = contract.CurrentDurationDays,
                PlannedEndDate = SupervisionRules.PlannedEnd(contract.CommencementDate, contract.CurrentDurationDays),
                JustifiedDays = contract.JustifiedDays,
                Limit = SupervisionChangeRules.Limit(contract),
                IsLumpSum = items.Count == 0,
                OnlyJustifiedDays = onlyDays,
                Items = items
            };
            if (dto.IsLumpSum || onlyDays) return dto;

            var taken = items.Where(i => i.BoqItemId != null).Select(i => i.BoqItemId!.Value).ToHashSet();
            var estimates = viewer.Has(SupervisionPermissions.ViewEstimatedPrices);
            dto.BoqItems = (await _boqs.GetCurrentItemsAsync(contract.ProjectId)).Where(i => !taken.Contains(i.Id))
                .OrderBy(i => i.SortOrder).ThenBy(i => i.Id)
                .Select(i => new SupervisionBoqItemDto
                {
                    Id = i.Id,
                    SortOrder = i.SortOrder,
                    Code = i.Code,
                    Section = i.Section,
                    Description = i.Description,
                    Unit = i.Unit,
                    Quantity = i.Quantity,
                    EstimatedUnitPrice = estimates ? i.EstimatedUnitPrice : null
                }).ToList();
            if (dto.BoqItems.Count > 0 && (await _boqs.GetForProjectAsync(contract.ProjectId)).FirstOrDefault(b => b.IsCurrent) is { } boq)
                dto.BoqCurrencyName = SupervisionRules.Name((SupervisionCurrency)boq.Currency);
            return dto;
        }
    }
}
