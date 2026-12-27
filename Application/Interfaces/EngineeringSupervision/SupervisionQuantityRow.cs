namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>
    /// سطر من ملف كميات محضر الحصر كما قُرئ (نصوص خام: التحقق في المعالج). ItemId معرّف البند في القالب، وSurvey قياس فريق المساحة
    /// في ملف الحصر الفعلي (فارغ في غيره، كما يفرغ فيه Execution وSupervision)
    /// </summary>
    public sealed record SupervisionQuantityRow(int Row, string ItemId, string Code, string Description, string Unit,
        string Execution, string Supervision, string Survey, string Contractor, string Note);
}
