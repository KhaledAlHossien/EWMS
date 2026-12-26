namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>سطر بند كما قُرئ من ملف Excel (نصوص خام: التحقق في المعالج)</summary>
    public sealed record SupervisionItemRow(int Row, string Code, string Section, string Description, string Unit, string Quantity, string UnitPrice);
}
