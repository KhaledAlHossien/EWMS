namespace Application.Interfaces.CentralStudies
{
    /// <summary>مشروع جارٍ للتذكيرات الدورية: نهايته المخططة ونسبة إنجازه المحسوبة وما أُرسل له من قبل</summary>
    public record StudyProjectReminderRow(int Id, int BranchId, string Code, string Name, int? ManagerUserId, DateTime PlannedEndDate,
        decimal Progress, DateTime? EndIn14NotifiedAt, DateTime? EndIn3NotifiedAt, DateTime? Progress80NotifiedAt);
}
