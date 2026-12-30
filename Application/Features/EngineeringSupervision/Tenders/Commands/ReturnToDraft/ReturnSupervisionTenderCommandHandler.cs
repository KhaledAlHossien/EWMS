using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.ReturnToDraft
{
    /// <summary>طلب معتمد لم يُعلن بعد يعود مسودة لتصحيحه: ينتظر من أعدّه حتى يحفظ تعديله، ثم يعود إلى من يعتمده</summary>
    public class ReturnSupervisionTenderCommandHandler : IRequestHandler<ReturnSupervisionTenderCommand, SupervisionTenderDto>
    {
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public ReturnSupervisionTenderCommandHandler(SupervisionTenderSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderDto> Handle(ReturnSupervisionTenderCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var tender = await _support.LoadOpenAsync(request.Id, viewer);
            SupervisionTenderRules.Ensure(tender, SupervisionTenderStatus.Approved, "يُعاد الطلب إلى مسودة");
            (tender.Status, tender.ReadyAt) = (SupervisionTenderStatus.Draft, null);
            return await _support.SaveAsync(tender, request.Dto.RowVersion, viewer, SupervisionLogAction.StatusChanged, "أعاد إلى مسودة", $"السبب: {request.Dto.Reason.Trim()}");
        }
    }
}
