using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies
{
    /// <summary>
    /// صاحب مرفق: حدوده وصلاحيتا العرض والتعديل عليه. AltViewPermission: صلاحية ثانية تكفي للعرض
    /// (ملفات المخططات ونسخها لمكتب الطباعة والأرشفة)
    /// </summary>
    public sealed record AttachmentOwner(
        StudyEntityType Type, int Id, int RequestId, int BranchId,
        string ViewPermission, string EditPermission, bool Closed, int? EditDepartmentId, int? ProjectManagerUserId = null,
        int? ProjectId = null, string? ClosedReason = null, DateTime? LockedBefore = null, string? AltViewPermission = null,
        string? KeepLastFileReason = null);   // غير فارغ = لا يُحذف آخر مرفق (مخطط بانتظار المراجعة)
}
