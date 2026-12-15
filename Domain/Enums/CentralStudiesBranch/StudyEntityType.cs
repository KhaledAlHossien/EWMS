namespace Domain.Enums.CentralStudiesBranch
{
    /// <summary>نوع السجل المتأثر في سجل الدراسة، ومالك المرفق</summary>
    public enum StudyEntityType
    {
        Request = 1,
        Assignment = 2,
        Response = 3,
        StartOrder = 4,
        Project = 5,
        Stage = 6,
        Task = 7,
        Drawing = 8,
        Version = 9,
        DesignApproval = 10,
        Attachment = 11,
        ProjectDepartment = 12,
        ProjectMember = 13,
        DiwanTransaction = 14,
        ExecutionSchedule = 15,  // الجدول الزمني لتنفيذ المشروع (المعرّف = رقم المشروع) — يُعتمد بالتواقيع (2026-12-10)
        QualityApproval = 16     // اعتماد خطوة ضبط الجودة (المعرّف = رقم المشروع): ضبط الجودة ثم رئيس الفرع (2026-12-12)
    }
}
