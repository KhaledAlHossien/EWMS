using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contractors;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.ActivityLogs.Queries.GetByContractor
{
    /// <summary>سجل المقاول: إضافته وتعديلاته وإيقافه وحرمانه ومرفقاته، لمن يرى المقاولين (السجل مشترك بين الفروع)</summary>
    public class GetSupervisionContractorLogQueryHandler : IRequestHandler<GetSupervisionContractorLogQuery, PagedResultDto<SupervisionActivityLogDto>>
    {
        private readonly ISupervisionActivityLogService _service;
        private readonly SupervisionContractorSupport _contractors;
        private readonly SupervisionKit _kit;

        public GetSupervisionContractorLogQueryHandler(ISupervisionActivityLogService service, SupervisionContractorSupport contractors, SupervisionKit kit)
        {
            _service = service;
            _contractors = contractors;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionActivityLogDto>> Handle(GetSupervisionContractorLogQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            if (!viewer.Has(SupervisionPermissions.ViewContractors)) throw new UnauthorizedAccessException("لا تملك صلاحية عرض المقاولين");
            var contractor = await _contractors.LoadAsync(request.ContractorId);
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Page, request.PageSize);
            var (items, total) = await _service.GetForEntityAsync(SupervisionEntityType.Contractor, contractor.Id, page, pageSize);
            return new PagedResultDto<SupervisionActivityLogDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
