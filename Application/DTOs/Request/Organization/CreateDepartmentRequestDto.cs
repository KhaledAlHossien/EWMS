using Domain.Enums.Organization;

namespace Application.DTOs.Request.Organization
{
    public class CreateDepartmentRequestDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int BranchId { get; set; }
        /// <summary>نوع القسم (DepartmentKind)؛ غير مُرسل أو فارغ = عام</summary>
        public DepartmentKind? Kind { get; set; }
    }
}
