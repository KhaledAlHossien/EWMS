namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>سطر من ملف مواد المطابقة كما قُرئ (نصوص خام: التحقق في المعالج)</summary>
    public sealed record SupervisionMaterialRow(int Row, string Code, string Material, string Unit, string Withdrawn, string Executed, string Returned,
        string UnitPrice, string Action);
}
