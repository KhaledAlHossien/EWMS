namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionVisitFilterDto
    {
        /// <summary>رقم الزيارة أو رقم الورقة أو كود المشروع أو اسمه أو اسم من خرج</summary>
        public string? Search { get; set; }
        public int? BranchId { get; set; }
        public int? ProjectId { get; set; }
        public int? ContractId { get; set; }
        /// <summary>1 دورية، 2 نهائية، 3 طارئة</summary>
        public int? VisitType { get; set; }
        /// <summary>1 مخططة، 2 تنتظر النتائج، 3 تنتظر الأرشفة، 4 مؤرشفة، 5 ملغاة</summary>
        public int? State { get; set; }
        /// <summary>موظف خرج أو يخرج إليها</summary>
        public int? UserId { get; set; }
        /// <summary>زياراتي (ومن يُدخل نتائج زياراته وحدها لا يرى غيرها)</summary>
        public bool Mine { get; set; }
        /// <summary>من تاريخ الزيارة (أو موعدها) وإليه</summary>
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
