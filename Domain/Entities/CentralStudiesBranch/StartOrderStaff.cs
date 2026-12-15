namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// الكوادر المخصصة لإعداد الدراسة في أمر البدء: عدد من كل اختصاص، بلا أسماء (اختصاص مرة واحدة لكل أمر) — قرار المستخدم 2026-12-15،
    /// بدل المهندسين المسمَّين، على مثال ResponseStaffEstimate في الرد. للتوثيق فقط: لا تُنسخ إلى المشروع ولا يُبنى عليها شيء.
    /// </summary>
    public class StartOrderStaff
    {
        public int StartOrderId { get; set; }
        public int DisciplineId { get; set; }
        public EngineeringDiscipline Discipline { get; set; } = null!;
        public int StaffCount { get; set; }
    }
}
