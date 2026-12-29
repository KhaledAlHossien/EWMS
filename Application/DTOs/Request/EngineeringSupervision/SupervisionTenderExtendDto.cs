namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionTenderExtendDto
    {
        /// <summary>نهاية التقديم الجديدة، بعد الحالية</summary>
        public DateTime ClosesAt { get; set; }
        public string Reason { get; set; } = string.Empty;
        public byte[]? RowVersion { get; set; }
    }
}
