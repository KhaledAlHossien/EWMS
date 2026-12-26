namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionExecutingBranchDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int ProjectsCount { get; set; }
        public byte[] RowVersion { get; set; } = [];
        public bool CanEdit { get; set; }
        /// <summary>غير مستعمل في أي مشروع؛ المستعمل يُعطَّل</summary>
        public bool CanDelete { get; set; }
    }
}
