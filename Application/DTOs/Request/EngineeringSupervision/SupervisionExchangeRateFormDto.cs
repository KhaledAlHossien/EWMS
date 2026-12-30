namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>سعر صرف عقد بالدولار: كم ليرة للدولار الواحد</summary>
    public class SupervisionExchangeRateFormDto
    {
        public decimal UsdToSypRate { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
