namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>عقد قيد التنفيذ لم يُرسل آخر تنبيهات مدته (التنبيه الدوري)</summary>
    /// <param name="DurationDays">المدة بعد أوامر التغيير</param>
    /// <param name="LastAlert">آخر تنبيه أُرسل؛ null = لا شيء بعد</param>
    public sealed record SupervisionContractTimeRow(int ContractId, string? Number, string Title, DateTime CommencementDate, int DurationDays, int? LastAlert,
        int JustifiedDays, decimal DailyPenaltyPercent, int? PenaltyDoublesEveryDays, decimal PenaltyCapPercent,
        int BranchId, int? FollowerUserId, string ProjectCode, string ProjectName);
}
