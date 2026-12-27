using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Findings.Queries.GetById
{
    /// <summary>الملاحظة بمتابعاتها عبر الزيارات وصورها كلها. تُعدَّل من نتائج الزيارة وحدها</summary>
    public class GetSupervisionFindingByIdQueryHandler : IRequestHandler<GetSupervisionFindingByIdQuery, SupervisionFindingDto>
    {
        private readonly ISupervisionFindingService _service;
        private readonly ISupervisionAttachmentService _attachments;
        private readonly SupervisionKit _kit;

        public GetSupervisionFindingByIdQueryHandler(ISupervisionFindingService service, ISupervisionAttachmentService attachments, SupervisionKit kit)
        {
            _service = service;
            _attachments = attachments;
            _kit = kit;
        }

        public async Task<SupervisionFindingDto> Handle(GetSupervisionFindingByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var owner = await _service.GetOwnerAsync(request.Id) ?? throw new KeyNotFoundException("الملاحظة غير موجودة");
            SupervisionRules.EnsureInScope(viewer, owner.BranchId);
            var dto = SupervisionFindingRules.Complete((await _service.GetDtoAsync(request.Id))!, DateTime.Today);
            dto.FollowUps = await _service.GetFollowUpsAsync(request.Id);
            foreach (var followUp in dto.FollowUps) followUp.ResultName = SupervisionRules.Name((SupervisionFollowUpResult)followUp.Result);
            dto.Photos = await _attachments.GetForFindingAsync(request.Id);
            return dto;
        }
    }
}
