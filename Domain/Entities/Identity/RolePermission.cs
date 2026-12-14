namespace Domain.Entities.Identity
{
    public class RolePermission
    {
        public int Id { get; set; }

        public required int RoleId { get; set; }
        public Role Role { get; set; } = null!;

        public required int PermissionId { get; set; }
        public Permission Permission { get; set; } = null!;
    }
}
