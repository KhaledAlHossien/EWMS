namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>بند في بطاقة التقييم وعلامته فيها (null = لم يُقيَّم)</summary>
    public sealed record SupervisionCriterionRow(int Id, int AxisNumber, string AxisTitle, string Text, bool IsActive, int? Score);
}
