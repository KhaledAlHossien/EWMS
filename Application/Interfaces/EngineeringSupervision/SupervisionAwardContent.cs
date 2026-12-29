namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>ما يُفحص في كتاب الترسية قبل إرساله للتوقيع: المحضر وأسعار العروض قد تُصحَّح بعد كتابة مسودته</summary>
    /// <param name="IsRecommended">الفائز هو ما أوصى به المحضر الآن</param>
    /// <param name="Price">سعر الفائز الآن</param>
    public sealed record SupervisionAwardContent(bool IsRecommended, decimal Value, decimal? Price);
}
