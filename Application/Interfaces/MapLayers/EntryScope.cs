using System.Linq.Expressions;
using Domain.Entities.MapLayers;

namespace Application.Interfaces.MapLayers
{
    /// <summary>
    /// سجلات الطبقات التي يراها المستخدم: كلها (نظرة المؤسسة)، أو سجلات طبقات فرعه (ViewBranchMapEntries)،
    /// أو ما أدخله قسمه. يحسبه MapLayerRules.EntryScopeFor.
    /// </summary>
    public sealed record EntryScope(bool All, int? BranchId, int? DepartmentId)
    {
        public static readonly EntryScope Everything = new(true, null, null);
        public static readonly EntryScope Nothing = new(false, null, null);

        public bool Includes(MapEntry e) =>
            All || (BranchId != null && e.BranchId == BranchId) || (DepartmentId != null && e.DepartmentId == DepartmentId);

        public Expression<Func<MapEntry, bool>> Predicate()
        {
            if (All) return e => true;
            if (BranchId is int branchId) return e => e.BranchId == branchId;
            if (DepartmentId is int departmentId) return e => e.DepartmentId == departmentId;
            return e => false;
        }
    }
}
