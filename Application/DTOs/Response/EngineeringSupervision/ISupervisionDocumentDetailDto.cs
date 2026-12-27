namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>تفاصيل وثيقة من نوع له حقول، ورأسها المشترك</summary>
    public interface ISupervisionDocumentDetailDto
    {
        SupervisionDocumentDto Document { get; set; }
    }
}
