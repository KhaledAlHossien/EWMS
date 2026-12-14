namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>قرار موقّع: 2 معتمد، 3 معتمد مع ملاحظات (الملاحظة مطلوبة)، 4 مرفوض (السبب مطلوب)</summary>
    public class StudyDecisionDto
    {
        public int Decision { get; set; }
        public string? Note { get; set; }
    }
}
