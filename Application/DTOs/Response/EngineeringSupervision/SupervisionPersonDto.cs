namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionPersonDto
    {
        /// <summary>null = اسم من خارج النظام</summary>
        public int? UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Title { get; set; }
    }
}
