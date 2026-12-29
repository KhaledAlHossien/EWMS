using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Commands.Delete
{
    /// <summary>سطر سُجّل خطأ، قبل بدء الفتح وبلا تأمين ولا مرفقات؛ والعارض الذي تراجع يُسجَّل انسحابه</summary>
    public class DeleteSupervisionBidCommandHandler : IRequestHandler<DeleteSupervisionBidCommand, Unit>
    {
        private readonly ISupervisionBidService _service;
        private readonly SupervisionBidSupport _support;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionBidCommandHandler(ISupervisionBidService service, SupervisionBidSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionBidCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var bid = await _support.LoadOpenAsync(request.Id, viewer);
            SupervisionTenderRules.Ensure(bid.Tender, SupervisionTenderStatus.Receiving, "يُحذف عرض من السجل");
            if (await _service.HasContentAsync(bid.Id)) throw new InvalidOperationException("للعرض تأمين أو مرفقات — احذفها أولاً، أو سجّل انسحابه");
            bid.Tender.UpdatedAt = DateTime.Now;
            await _service.DeleteAsync(bid);
            await _support.LogAsync(bid, SupervisionLogAction.Deleted, "حذف");
            return Unit.Value;
        }
    }
}
