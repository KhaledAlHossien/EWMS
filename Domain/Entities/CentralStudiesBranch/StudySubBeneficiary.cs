namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// جهة فرعية تتبع جهة مستفيدة رئيسية واحدة (مديرية أو دائرة… تابعة للوزارة)، وتُختار في الطلب بعد الجهة الرئيسية.
    /// الاسم فريد داخل جهتها الرئيسية، ولا تنتقل إلى جهة رئيسية أخرى ما دامت مستعملة في طلبات.
    /// </summary>
    public class StudySubBeneficiary
    {
        public int Id { get; set; }
        public int MainBeneficiaryId { get; set; }
        public StudyBeneficiary MainBeneficiary { get; set; } = null!;
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
