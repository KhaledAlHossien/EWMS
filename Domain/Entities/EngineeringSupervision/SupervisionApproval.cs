using Domain.Entities.Identity;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// اسم على الوثيقة بترتيبه: في الزيارة من خرج إليها، وفي غيرها من وقّع الورقة. موظف في النظام أو اسم كما كُتب، واحد منهما
    /// بالضبط (قيد CHECK). الورق يُوقَّع خارج النظام؛ التوقيع الإلكتروني بصفته وقراره يأتي مع وثائق الاستلام (المرحلة 3).
    /// </summary>
    public class SupervisionApproval
    {
        public int Id { get; set; }

        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        public int SortOrder { get; set; }

        public int? UserId { get; set; }
        public User? User { get; set; }
        public string? PersonName { get; set; }
        /// <summary>الصفة: ممثل الجهة المالكة، المقاول، رئيس الفرع…</summary>
        public string? Title { get; set; }
    }
}
