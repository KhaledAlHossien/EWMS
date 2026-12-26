namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>مشروع جارٍ وآخر تحديث له وآخر تنبيه بانقطاعه — للتنبيه الدوري</summary>
    public sealed record SupervisionStaleRow(int ProjectId, int BranchId, string Code, string Name, int? FollowerUserId,
        DateTime LastActivityAt, DateTime? NotifiedAt);
}
