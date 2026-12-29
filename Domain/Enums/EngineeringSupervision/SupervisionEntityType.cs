namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>نوع السجل المتأثر في سجل نشاط الإشراف. الأربعة الأولى والوثيقة وعملية التعاقد والعرض هي أيضاً أصحاب المرفقات (ownerType)</summary>
    public enum SupervisionEntityType
    {
        Project = 1,
        Contract = 2,
        Contractor = 3,
        Guarantee = 4,
        Boq = 5,
        Attachment = 6,
        Settings = 7,          // المعرّف = رقم الفرع
        ExecutingBranch = 8,
        Document = 9,          // وثيقة بأي نوع، ومنها الزيارة ومحضر الحصر ومطابقة المواد
        Tender = 10,           // عملية تعاقد
        Bid = 11,              // عرض مقاول
        Complaint = 12         // تظلم عارض
    }
}
