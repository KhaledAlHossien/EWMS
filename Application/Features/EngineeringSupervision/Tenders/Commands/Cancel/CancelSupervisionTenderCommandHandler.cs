using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Cancel
{
    /// <summary>إلغاء عملية لم ينته أمرها، ولا عقد قائم منها</summary>
    public class CancelSupervisionTenderCommandHandler : IRequestHandler<CancelSupervisionTenderCommand, SupervisionTenderDto>
    {
        private readonly SupervisionTenderNotices _notices;
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public CancelSupervisionTenderCommandHandler(SupervisionTenderNotices notices, SupervisionTenderSupport support, SupervisionKit kit)
        {
            _notices = notices;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderDto> Handle(CancelSupervisionTenderCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var tender = await _support.LoadOpenAsync(request.Id, viewer);
            if (!SupervisionTenderRules.CanCancel(tender.Status)) throw new InvalidOperationException($"عملية التعاقد {SupervisionRules.Name(tender.Status)} — انتهى أمرها");
            await _support.EnsureNothingInSigningAsync(tender.Id);
            await _support.EnsureNoContractAsync(tender.Id, "إلغاء العملية");
            tender.ClosingCause = (SupervisionTenderClosingCause?)request.Dto.Cause ?? SupervisionTenderClosingCause.Other;
            tender.Status = SupervisionTenderStatus.Cancelled;
            tender.ClosingReason = request.Dto.Reason.Trim();
            var dto = await _support.SaveAsync(tender, request.Dto.RowVersion, viewer, SupervisionLogAction.Cancelled, "ألغى", $"السبب: {tender.ClosingReason}");
            HashSet<int> told = [viewer.Id];
            var now = DateTime.Now;
            await _notices.GuaranteesAsync(tender, told, now);
            await _notices.ProgressAsync(tender, told, "أُلغيت عملية تعاقد", tender.ClosingReason, now);
            return dto;
        }
    }
}
