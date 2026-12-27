namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionVisitCheckDto
    {
        public int Id { get; set; }
        public int? ContractItemId { get; set; }
        public string? ContractItemCode { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string? Reference { get; set; }
        public int Result { get; set; }
        public string ResultName { get; set; } = string.Empty;
        public int? FindingId { get; set; }
        public int? FindingRefNumber { get; set; }
    }
}
