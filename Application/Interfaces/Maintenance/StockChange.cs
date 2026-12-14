namespace Application.Interfaces.Maintenance
{
    /// <summary>نتيجة حركة مخزون: الرصيد قبلها وبعدها ومتوسط السعر بعدها (لقرار تنبيه الحد الأدنى)</summary>
    public sealed record StockChange(decimal Before, decimal After, decimal AverageCost);
}
