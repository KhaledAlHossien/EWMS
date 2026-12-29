using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Commands.Withdraw
{
    /// <summary>انسحاب عارض ما دام ينافس وقبل الترسية، أو التراجع عن تسجيله. وانسحاب الفائز بعد الترسية خطوة في العملية</summary>
    public class WithdrawSupervisionBidCommandHandler : IRequestHandler<WithdrawSupervisionBidCommand, SupervisionBidDto>
    {
        private readonly SupervisionBidSupport _support;
        private readonly ISupervisionRetry _retry;
        private readonly SupervisionKit _kit;

        public WithdrawSupervisionBidCommandHandler(SupervisionBidSupport support, ISupervisionRetry retry, SupervisionKit kit)
        {
            _support = support;
            _retry = retry;
            _kit = kit;
        }

        public Task<SupervisionBidDto> Handle(WithdrawSupervisionBidCommand request, CancellationToken ct) => _retry.RunAsync(() => WithdrawAsync(request), ct);

        private async Task<SupervisionBidDto> WithdrawAsync(WithdrawSupervisionBidCommand request)
        {
            var viewer = await _kit.ViewerAsync();
            var bid = await _support.LoadOpenAsync(request.Id, viewer);
            var tender = bid.Tender;
            var reason = SupervisionRules.Clean(request.Dto.Reason);
            if (request.Dto.Withdraw)
            {
                if (!SupervisionTenderRules.CanWithdraw(tender.Status, bid.Status))
                    throw new InvalidOperationException(tender.Status == SupervisionTenderStatus.Awarded
                        ? "أُرسيت العملية — سجّل انسحاب الفائز من العملية نفسها"
                        : $"العرض {SupervisionRules.Name(bid.Status)} في عملية {SupervisionRules.Name(tender.Status)} — لا يُسجَّل انسحابه");
                await _support.EnsureUnlockedAsync(tender);
                (bid.Status, bid.ExclusionReason) = (SupervisionBidStatus.Withdrawn, reason);
                return await _support.SaveAsync(bid, request.Dto.RowVersion, viewer, SupervisionLogAction.StatusChanged, "سجّل انسحاب", $"السبب: {reason}");
            }

            if (bid.Status != SupervisionBidStatus.Withdrawn) throw new InvalidOperationException("العرض ليس منسحباً");
            await _support.EnsureUnlockedAsync(tender);
            bid.Status = SupervisionTenderRules.Restored(tender.Path, tender.Status, bid.DocsScore, bid.TechnicalScore)
                ?? throw new InvalidOperationException($"عملية التعاقد {SupervisionRules.Name(tender.Status)}، وفاتت هذا العرض مرحلة وهو منسحب — لا يعود إلى المنافسة");
            bid.ExclusionReason = null;
            return await _support.SaveAsync(bid, request.Dto.RowVersion, viewer, SupervisionLogAction.StatusChanged, "تراجع عن انسحاب", reason == null ? null : $"السبب: {reason}");
        }
    }
}
