namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>جهة فرعية: تتبع جهة مستفيدة رئيسية واحدة</summary>
    public class StudySubBeneficiaryFormDto
    {
        public int MainBeneficiaryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
