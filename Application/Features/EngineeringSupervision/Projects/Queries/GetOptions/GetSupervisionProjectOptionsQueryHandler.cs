using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Projects.Queries.GetOptions
{
    /// <summary>مشاريع فرعه لقائمة اختيار أو فلتر: الكود والاسم والحالة، لمن لا يرى صفحة المشاريع أيضاً</summary>
    public class GetSupervisionProjectOptionsQueryHandler : IRequestHandler<GetSupervisionProjectOptionsQuery, List<SupervisionProjectOptionDto>>
    {
        private const int Limit = 50;
        private readonly ISupervisionProjectService _service;
        private readonly SupervisionKit _kit;

        public GetSupervisionProjectOptionsQueryHandler(ISupervisionProjectService service, SupervisionKit kit)
        {
            _service = service;
            _kit = kit;
        }

        public async Task<List<SupervisionProjectOptionDto>> Handle(GetSupervisionProjectOptionsQuery request, CancellationToken ct)
        {
            var rows = await _service.GetOptionsAsync(request.Search, SupervisionRules.BranchLimit(await _kit.ViewerAsync()), request.BranchId, Limit);
            foreach (var row in rows) row.StatusName = SupervisionRules.Name((SupervisionProjectStatus)row.Status);
            return rows;
        }
    }
}
