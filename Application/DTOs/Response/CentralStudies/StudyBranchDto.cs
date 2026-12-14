namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>فرع دراسة: المركزية أو فرع جغرافي، تحت فرع الدراسات في النظام</summary>
    public class StudyBranchDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Track { get; set; }
        public string TrackName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        /// <summary>له طلبات: لا يتغير رمزه ولا مساره ولا يُحذف (يُعطَّل)</summary>
        public bool InUse { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
