namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>بطاقة التحقق قبل توقيع العقد: الإجابات كلها (ما غاب عنها = لم يُفحص)</summary>
    public class SupervisionContractChecklistDto
    {
        public List<SupervisionChecklistAnswerFormDto> Answers { get; set; } = [];
        public byte[]? RowVersion { get; set; }
    }
}
