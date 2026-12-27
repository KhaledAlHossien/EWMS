namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>نسبة إنجاز بتاريخها، ومعها قيمة المنفَّذ إن كانت مقيسة من البنود</summary>
    public sealed record SupervisionProgressPoint(decimal Percent, DateTime At, decimal? ExecutedValue = null);
}
