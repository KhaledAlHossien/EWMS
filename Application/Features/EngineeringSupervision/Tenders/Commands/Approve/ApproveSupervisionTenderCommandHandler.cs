using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Approve
{
    /// <summary>الطلب مكتمل ويُعتمد للإعلان: المباشر بمبرره، وغيره بحجز اعتماد ومعايير تبلغ حد النجاح</summary>
    public class ApproveSupervisionTenderCommandHandler : IRequestHandler<ApproveSupervisionTenderCommand, SupervisionTenderDto>
    {
        private readonly SupervisionTenderNotices _notices;
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public ApproveSupervisionTenderCommandHandler(SupervisionTenderNotices notices, SupervisionTenderSupport support, SupervisionKit kit)
        {
            _notices = notices;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderDto> Handle(ApproveSupervisionTenderCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var tender = await _support.LoadOpenAsync(request.Id, viewer);
            SupervisionTenderRules.Ensure(tender, SupervisionTenderStatus.Draft, "يُعتمد الطلب");
            if (SupervisionTenderRules.ApprovalProblem(tender) is string problem) throw new InvalidOperationException(problem);
            tender.Status = SupervisionTenderStatus.Approved;
            var dto = await _support.SaveAsync(tender, request.Dto.RowVersion, viewer, SupervisionLogAction.Approved, "اعتمد");
            await _notices.StepAsync(tender, [viewer.Id], "طلب تعاقد جاهز للإعلان", "اعتُمد، ويُعلن عنه ليبدأ استلام العروض", DateTime.Now, SupervisionPermissions.AnnounceTender);
            return dto;
        }
    }
}
