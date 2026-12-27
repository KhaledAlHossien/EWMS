using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Approvals.Queries.GetPending
{
    /// <summary>«بانتظار توقيعي»: ما جاء دوره من تواقيعي، بمناصبي وعضويتي في اللجان، الأقدم انتظاراً أولاً</summary>
    public class GetPendingSupervisionApprovalsQueryHandler : IRequestHandler<GetPendingSupervisionApprovalsQuery, PagedResultDto<SupervisionPendingApprovalDto>>
    {
        private readonly ISupervisionApprovalService _service;
        private readonly SupervisionKit _kit;

        public GetPendingSupervisionApprovalsQueryHandler(ISupervisionApprovalService service, SupervisionKit kit)
        {
            _service = service;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionPendingApprovalDto>> Handle(GetPendingSupervisionApprovalsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Page, request.PageSize);
            var (items, total) = await _service.GetPendingAsync(viewer.Id, viewer.Has(SupervisionPermissions.SignAsMember),
                SupervisionSigningRules.RolesOf(viewer), SupervisionRules.BranchLimit(viewer), page, pageSize);
            foreach (var item in items)
            {
                var (kind, role) = ((SupervisionDocumentKind)item.DocumentKind, (SupervisionSignerRole?)item.Role);
                item.DocumentKindName = SupervisionRules.Name(kind);
                item.Capacity = SupervisionSigningRules.Capacity((SupervisionApprovalKind)item.SignatureKind, role, item.Title);
                item.IsClearance = SupervisionSigningRules.IsClearance(kind, role);
                item.WaitingDays = Math.Max(0, (DateTime.Today - item.WaitingSince.Date).Days);
            }
            return new PagedResultDto<SupervisionPendingApprovalDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
