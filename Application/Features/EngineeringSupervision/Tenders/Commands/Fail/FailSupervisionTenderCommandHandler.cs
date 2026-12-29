using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Fail
{
    /// <summary>إعلان فشل العملية قبل الترسية بسبب مكتوب؛ وتُعاد بطلب جديد</summary>
    public class FailSupervisionTenderCommandHandler : IRequestHandler<FailSupervisionTenderCommand, SupervisionTenderDto>
    {
        private readonly SupervisionTenderNotices _notices;
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public FailSupervisionTenderCommandHandler(SupervisionTenderNotices notices, SupervisionTenderSupport support, SupervisionKit kit)
        {
            _notices = notices;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderDto> Handle(FailSupervisionTenderCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var tender = await _support.LoadOpenAsync(request.Id, viewer);
            if (!SupervisionTenderRules.CanFail(tender.Status)) throw new InvalidOperationException($"عملية التعاقد {SupervisionRules.Name(tender.Status)} — يُعلن الفشل بعد الإعلان وقبل الترسية");
            await _support.EnsureNothingInSigningAsync(tender.Id);
            tender.ClosingCause = (SupervisionTenderClosingCause?)request.Dto.Cause ?? SupervisionTenderRules.FailureCause(tender);
            tender.Status = SupervisionTenderStatus.Failed;
            tender.ClosingReason = request.Dto.Reason.Trim();
            var dto = await _support.SaveAsync(tender, request.Dto.RowVersion, viewer, SupervisionLogAction.Closed, "أعلن فشل", $"السبب: {tender.ClosingReason}");
            HashSet<int> told = [viewer.Id];
            var now = DateTime.Now;
            await _notices.GuaranteesAsync(tender, told, now);
            await _notices.ProgressAsync(tender, told, "فشلت عملية تعاقد", tender.ClosingReason, now);
            return dto;
        }
    }
}
