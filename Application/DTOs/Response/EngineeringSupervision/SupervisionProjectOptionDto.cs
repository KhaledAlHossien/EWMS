namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>مشروع في قائمة اختيار أو فلتر</summary>
    public class SupervisionProjectOptionDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
    }
}
