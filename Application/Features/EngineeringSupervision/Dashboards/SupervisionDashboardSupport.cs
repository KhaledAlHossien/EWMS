using Application.Common;
using Application.Interfaces.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Dashboards
{
    /// <summary>أي فرع تعرضه اللوحة والمؤشرات: فرع المستخدم، ومن له نظرة المؤسسة يختار فرعاً أو يرى الكل</summary>
    public class SupervisionDashboardSupport
    {
        private readonly ISupervisionDashboardService _service;

        public SupervisionDashboardSupport(ISupervisionDashboardService service) => _service = service;

        /// <summary>null = كل الفروع؛ 0 = حساب بلا فرع ولا نظرة مؤسسة (لا نتائج)</summary>
        public static int? Limit(Viewer viewer, int? branchId)
        {
            if (branchId is int chosen) SupervisionRules.EnsureInScope(viewer, chosen);
            return SupervisionRules.BranchLimit(viewer) ?? branchId;
        }

        public async Task<string?> BranchNameAsync(int? limit) =>
            limit is int branch ? (await _service.GetBranchNamesAsync([branch])).GetValueOrDefault(branch) : null;
    }
}
