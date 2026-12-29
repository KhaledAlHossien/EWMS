namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>وثيقة من وثائق العملية: محضر جلسة (62) أو كتاب ترسية (63) أو إخطارها (64)</summary>
    public class SupervisionTenderPaperDto
    {
        public int DocumentId { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        /// <summary>للمحضر: 1 الوثائق، 2 الفني، 3 المالي</summary>
        public int? Phase { get; set; }
        public string? PhaseName { get; set; }
        public string Number { get; set; } = string.Empty;
        public DateTime DocumentDate { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
    }
}
