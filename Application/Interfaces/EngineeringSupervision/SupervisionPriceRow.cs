namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>سطر من ملف كميات الكشوف كما قُرئ (نصوص خام: التحقق في المعالج). ItemId معرّف البند في القالب</summary>
    public sealed record SupervisionPriceRow(int Row, string ItemId, string Code, string Description, string Unit, string Statements, string Note);
}
