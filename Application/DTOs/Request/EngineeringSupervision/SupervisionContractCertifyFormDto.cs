namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionContractCertifyFormDto
    {
        public DateTime CertifiedDate { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
