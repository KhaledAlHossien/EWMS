using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Commands.EnterPrice
{
    /// <summary>المغلف المالي لعرض وصل إليه. نموذج بلا سعر ولا أسعار بنود يمسح ما أُدخل</summary>
    public class EnterSupervisionBidPriceCommandHandler : IRequestHandler<EnterSupervisionBidPriceCommand, SupervisionBidDto>
    {
        private readonly ISupervisionBidService _service;
        private readonly SupervisionBidSupport _support;
        private readonly ISupervisionRetry _retry;
        private readonly SupervisionKit _kit;

        public EnterSupervisionBidPriceCommandHandler(ISupervisionBidService service, SupervisionBidSupport support, ISupervisionRetry retry, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _retry = retry;
            _kit = kit;
        }

        public Task<SupervisionBidDto> Handle(EnterSupervisionBidPriceCommand request, CancellationToken ct) => _retry.RunAsync(() => EnterAsync(request), ct);

        private async Task<SupervisionBidDto> EnterAsync(EnterSupervisionBidPriceCommand request)
        {
            var viewer = await _kit.ViewerAsync();
            var dto = request.Dto;
            var bid = await _support.LoadInPhaseAsync(request.Id, SupervisionTenderPhase.Financial, "تُدخل الأسعار", viewer);
            await _service.LoadPricesAsync(bid);
            if (dto.Items != null) SupervisionBidSupport.ApplyPrices(bid, dto.Items);
            var before = bid.Price;
            bid.Price = dto.Price ?? SupervisionBidSupport.ItemsTotal(bid);
            if (bid.Price == 0) throw new InvalidOperationException("سعر العرض صفر — راجع أسعار البنود أو اكتب السعر الإجمالي");
            (bid.DurationDays, bid.OfferNotes) = (dto.DurationDays, SupervisionRules.Clean(dto.OfferNotes));
            var currency = SupervisionRules.Name(bid.Tender.Currency);
            return await _support.SaveAsync(bid, dto.RowVersion, viewer, SupervisionLogAction.Edited, bid.Price == null ? "مسح سعر" : before == null ? "أدخل سعر" : "عدّل سعر",
                new SupervisionChanges().Add($"السعر ({currency})", before, bid.Price).Text);
        }
    }
}
