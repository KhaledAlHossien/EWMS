namespace Application.DTOs.Request.Maintenance
{
    /// <summary>تسوية: فرق الكمية (موجب = زيادة بالجرد، سالب = نقص أو تالف) مع السبب</summary>
    public class AdjustSparePartDto
    {
        public decimal Delta { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
