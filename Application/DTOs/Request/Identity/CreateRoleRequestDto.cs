namespace Application.DTOs.Request.Identity
{
    public class CreateRoleRequestDto
    {
        public string Name { get; set; } = string.Empty;
        public List<int> PermissionIds { get; set; } = [];
    }
}
