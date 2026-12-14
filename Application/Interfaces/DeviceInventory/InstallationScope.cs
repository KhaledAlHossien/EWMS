using System.Linq.Expressions;
using Domain.Entities.DeviceInventory;

namespace Application.Interfaces.DeviceInventory
{
    /// <summary>
    /// التركيبات التي يراها المستخدم (2026-10-11): كلها (نظرة المؤسسة)، أو تركيبات فرعه (ViewBranchDevices)،
    /// أو تركيبات قسمه. لا قسم ولا فرع = لا شيء. يحسبه DeviceInventoryRules.ScopeFor.
    /// </summary>
    public sealed record InstallationScope(bool All, int? BranchId, int? DepartmentId)
    {
        public static readonly InstallationScope Everything = new(true, null, null);
        public static readonly InstallationScope Nothing = new(false, null, null);

        public bool Includes(DeviceSite i) =>
            All || (BranchId != null && i.BranchId == BranchId) || (DepartmentId != null && i.DepartmentId == DepartmentId);

        /// <summary>نفس الشرط لاستعلامات EF</summary>
        public Expression<Func<DeviceSite, bool>> Predicate()
        {
            if (All) return ds => true;
            if (BranchId is int branchId) return ds => ds.BranchId == branchId;
            if (DepartmentId is int departmentId) return ds => ds.DepartmentId == departmentId;
            return ds => false;
        }
    }
}
