namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>أين وصل استلام العقد: خطواته بترتيبها، من كتاب انتهاء الأعمال حتى الاستلام النهائي وتقييم المقاول</summary>
    public class SupervisionAcceptanceProgressDto
    {
        public SupervisionDocumentContractDto Contract { get; set; } = new();
        /// <summary>ملاحظات مفتوحة على العقد: تمنع إرسال مطابقة الكشوف ومحضر الاستلام النهائي للتوقيع</summary>
        public int OpenFindings { get; set; }
        public List<SupervisionAcceptanceStepDto> Steps { get; set; } = [];
    }
}
