using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Extend
{
    /// <summary>تمديد التقديم ما لم يبدأ الفتح، ولو انتهت مدته بلا عروض</summary>
    public class ExtendSupervisionTenderCommandHandler : IRequestHandler<ExtendSupervisionTenderCommand, SupervisionTenderDto>
    {
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public ExtendSupervisionTenderCommandHandler(SupervisionTenderSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderDto> Handle(ExtendSupervisionTenderCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var tender = await _support.LoadOpenAsync(request.Id, viewer);
            SupervisionTenderRules.Ensure(tender, SupervisionTenderStatus.Receiving, "يُمدَّد التقديم");
            var (before, after) = (tender.ClosesAt!.Value, SupervisionRules.Local(request.Dto.ClosesAt));
            if (after <= before) throw new InvalidOperationException($"النهاية الجديدة بعد الحالية ({before:yyyy/MM/dd HH:mm})");
            tender.ClosesAt = after;
            (tender.CommitteeAlertAt, tender.OpeningAlertAt) = (null, null);
            return await _support.SaveAsync(tender, request.Dto.RowVersion, viewer, SupervisionLogAction.Edited, "مدّد التقديم في",
                $"نهاية التقديم: {before:yyyy/MM/dd HH:mm} ← {after:yyyy/MM/dd HH:mm}\nالسبب: {request.Dto.Reason.Trim()}");
        }
    }
}
