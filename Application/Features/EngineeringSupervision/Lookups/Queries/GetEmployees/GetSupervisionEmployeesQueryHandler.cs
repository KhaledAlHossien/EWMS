using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Lookups.Queries.GetEmployees
{
    /// <summary>موظفو فرع الإشراف النشطون لاختيار متابع المشروع. من يتصفح المؤسسة يحدد الفرع</summary>
    public class GetSupervisionEmployeesQueryHandler : IRequestHandler<GetSupervisionEmployeesQuery, List<SupervisionEmployeeDto>>
    {
        private readonly ISupervisionLookupService _service;
        private readonly SupervisionKit _kit;

        public GetSupervisionEmployeesQueryHandler(ISupervisionLookupService service, SupervisionKit kit)
        {
            _service = service;
            _kit = kit;
        }

        public async Task<List<SupervisionEmployeeDto>> Handle(GetSupervisionEmployeesQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var branchId = request.BranchId ?? SupervisionRules.BranchLimit(viewer) ?? throw new InvalidOperationException("اختر فرع الإشراف");
            if (branchId == 0) return [];   // مستخدم بلا فرع وبلا نظرة مؤسسة لا يرى أحداً
            SupervisionRules.EnsureInScope(viewer, branchId);
            return await _service.GetEmployeesAsync(branchId);
        }
    }
}
