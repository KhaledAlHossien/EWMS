using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.CreateContract
{
    /// <summary>
    /// عقد قيد الإعداد من الترسية: الفائز وقيمته ومدته من كتابها، وشروطه من الطلب، وبنوده ما طُرح بأسعار الفائز. يُكمل ويُوقَّع كأي عقد.
    /// </summary>
    public class CreateSupervisionTenderContractCommandHandler : IRequestHandler<CreateSupervisionTenderContractCommand, SupervisionContractDto>
    {
        private readonly ISupervisionTenderService _service;
        private readonly ISupervisionBidService _bids;
        private readonly ISupervisionTenderAwardService _awards;
        private readonly SupervisionContractSupport _contracts;
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionTenderContractCommandHandler(ISupervisionTenderService service, ISupervisionBidService bids, ISupervisionTenderAwardService awards,
            SupervisionContractSupport contracts, SupervisionTenderSupport support, SupervisionKit kit)
        {
            _service = service;
            _bids = bids;
            _awards = awards;
            _contracts = contracts;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractDto> Handle(CreateSupervisionTenderContractCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var tender = await _support.LoadOpenAsync(request.Id, viewer);
            SupervisionTenderRules.Ensure(tender, SupervisionTenderStatus.Awarded, "يُنشأ العقد");
            await _support.EnsureNoContractAsync(tender.Id, "إنشاء عقد جديد");
            if (request.Dto.UsdToSypRate != null && tender.Currency != SupervisionCurrency.Usd)
                throw new InvalidOperationException(SupervisionContractSupport.RateForDollarOnly);
            var award = await _awards.GetCurrentAsync(tender.Id) ?? throw new InvalidOperationException("لا كتاب ترسية مؤرشف لهذه العملية");
            var winner = tender.Bids.First(b => b.Id == award.BidId);

            var contract = new SupervisionContract
            {
                ProjectId = tender.ProjectId,
                Project = tender.Project,
                TenderId = tender.Id,
                Tender = tender,
                ContractorId = await _contracts.EligibleContractorAsync(winner.ContractorId),
                Title = tender.Title,
                Scope = tender.Scope,
                Status = SupervisionContractStatus.Preparing,
                Currency = tender.Currency,
                UsdToSypRate = request.Dto.UsdToSypRate,
                Value = award.Value,
                DurationDays = award.DurationDays,
                PaymentTerms = tender.PaymentTerms,
                CreatedByUserId = viewer.Id,
                CreatedAt = DateTime.Now
            };
            SupervisionRules.CopyTerms(tender, contract);
            // بلا أسعار إفرادية (عرض بسعر إجمالي) تدخل البنود بسعر صفر، ولا يُوقَّع العقد قبل تسعيرها
            contract.Items = (await _bids.GetPricesAsync(winner.Id, tender.Id)).Select((p, i) => new SupervisionContractItem
            {
                BoqItemId = p.BoqItemId,
                SortOrder = i + 1,
                Code = p.Code,
                Description = p.Description,
                Unit = p.Unit,
                Quantity = p.Quantity,
                UnitPrice = p.UnitPrice ?? 0
            }).ToList();
            tender.UpdatedAt = contract.CreatedAt;
            await _service.AddContractAsync(tender, contract, request.Dto.RowVersion);

            await _kit.LogAsync(tender.Project, SupervisionEntityType.Contract, contract.Id, SupervisionLogAction.Created,
                $"أنشأ العقد {SupervisionContractSupport.Label(contract)} من عملية التعاقد {tender.Number}",
                $"المقاول: {winner.Contractor.Name}\nالقيمة: {SupervisionChanges.Number(contract.Value)} {SupervisionRules.Name(contract.Currency)}\nالبنود: {contract.Items.Count}");
            return await _contracts.DetailAsync(contract.Id, viewer);
        }
    }
}
