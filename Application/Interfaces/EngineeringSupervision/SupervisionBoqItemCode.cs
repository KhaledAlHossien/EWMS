namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>كود بند في نسخة من جدول الكميات (لحساب المتعاقد عليه بين النسخ)</summary>
    public sealed record SupervisionBoqItemCode(int BoqId, int ItemId, string Code);
}
