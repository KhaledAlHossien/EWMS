namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>ملحق عقد: رأس وثيقته، وأمر التغيير الذي صدر عنه (جهة الطلب والأثر على القيمة والمدة والبنود)</summary>
    public class SupervisionContractAnnexDto : ISupervisionDocumentDetailDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();
        public SupervisionContractChangeDto Change { get; set; } = new();
    }
}
