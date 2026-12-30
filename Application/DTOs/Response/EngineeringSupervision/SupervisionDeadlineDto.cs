namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionDeadlineDto
    {
        /// <summary>SupervisionDeadlineKind</summary>
        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        /// <summary>SupervisionEntityType: ‏10 عملية تعاقد، 9 وثيقة (قرار اللجنة أو إنذار مقاول)، 4 كفالة</summary>
        public int EntityType { get; set; }
        public int EntityId { get; set; }
        /// <summary>رقم العملية أو القرار أو الإنذار أو الكفالة</summary>
        public string? Number { get; set; }
        public string Title { get; set; } = string.Empty;
        public int BranchId { get; set; }
        /// <summary>فارغ لقراري لجنتي الفض</summary>
        public int? ProjectId { get; set; }
        public string? ProjectCode { get; set; }
        public string? ProjectName { get; set; }
        public DateTime DueDate { get; set; }
        /// <summary>سالب = فات بهذا العدد من الأيام</summary>
        public int DaysLeft { get; set; }
        public bool IsOverdue { get; set; }
    }
}
