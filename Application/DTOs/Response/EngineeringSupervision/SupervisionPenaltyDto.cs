namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>كتاب غرامة تأخير: رأس الوثيقة وحسابها. أرقامه تُجمَّد عند إرساله للتوقيع</summary>
    public class SupervisionPenaltyDto : SupervisionPenaltyCalculationDto, ISupervisionDocumentDetailDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();
    }
}
