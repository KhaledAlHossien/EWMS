namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>اسم على وثيقة: موظف من فرع الإشراف (userId، ويُهمل name)، أو اسم كما كُتب على الورقة (name)</summary>
    public class SupervisionPersonFormDto
    {
        public int? UserId { get; set; }
        public string? Name { get; set; }
        /// <summary>الصفة: ممثل الجهة المالكة، المقاول، رئيس اللجنة…</summary>
        public string? Title { get; set; }
    }
}
