namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>سطر من ملف كميات محضر الحصر كما قُرئ (نصوص خام: التحقق في المعالج). ItemId معرّف البند في القالب</summary>
    public sealed record SupervisionQuantityRow(int Row, string ItemId, string Code, string Description, string Unit,
        string Execution, string Supervision, string Contractor, string Note);
}
