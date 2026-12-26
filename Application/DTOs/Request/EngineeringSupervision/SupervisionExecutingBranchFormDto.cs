namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionExecutingBranchFormDto
    {
        /// <summary>عند الإضافة ولنظرة المؤسسة فقط؛ لا يتغيّر بالتعديل</summary>
        public int? BranchId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public byte[]? RowVersion { get; set; }
    }
}
