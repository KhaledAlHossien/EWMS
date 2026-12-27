using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Approvals
{
    /// <summary>خطوة توقيع: أعضاء اللجنة، أو مناصب. تواقيع الخطوة الواحدة بأي ترتيب، والخطوة التالية تنتظرها كلها</summary>
    /// <param name="IsClearance">مخالصات أقسام: لكل منها ملاحظته وحسمه</param>
    public sealed record SupervisionSigningStep(bool Members, IReadOnlyList<SupervisionSignerRole> Roles, bool IsClearance = false);
}
