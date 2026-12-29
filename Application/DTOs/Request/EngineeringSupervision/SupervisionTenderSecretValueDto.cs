namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionTenderSecretValueDto
    {
        /// <summary>بعملة العملية؛ null = يُمسح</summary>
        public decimal? Value { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
