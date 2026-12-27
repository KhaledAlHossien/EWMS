namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionCommitteeMemberDto
    {
        /// <summary>null = اسم من خارج النظام</summary>
        public int? UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Role { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public string? JobTitle { get; set; }
        /// <summary>يوقّع محضر لجنته في النظام؛ false = يوقّع على الورق وتُرفع صورته. null للجنة لا توقّع في النظام (لجنة التنفيذ)</summary>
        public bool? SignsElectronically { get; set; }
    }
}
