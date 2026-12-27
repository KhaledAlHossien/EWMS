using System.Text.Json.Serialization;

namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>توقيع إلكتروني على وثيقة: بمنصب أو بعضوية لجنة، وقد يكون مخالصة قسم بملاحظته وحسمه</summary>
    public class SupervisionSignatureDto
    {
        public int Id { get; set; }
        /// <summary>1 بالمنصب، 2 بعضوية اللجنة</summary>
        public int Kind { get; set; }
        /// <summary>المنصب (للنوع 1)</summary>
        public int? Role { get; set; }
        /// <summary>صفته: رئيس الفرع، المالية، رئيس اللجنة…</summary>
        public string Capacity { get; set; } = string.Empty;
        /// <summary>مخالصة قسم في محضر الاستلام المؤقت (تقبل حسماً)</summary>
        public bool IsClearance { get; set; }
        /// <summary>رقم خطوته: تواقيع الخطوة الواحدة بأي ترتيب، والتالية تنتظرها كلها</summary>
        public int Step { get; set; }
        /// <summary>ترتيبه داخل خطوته كما في النموذج الورقي</summary>
        [JsonIgnore] public int Order { get; set; }

        /// <summary>العضو، أو من وقّع بالمنصب (null حتى يوقّع)</summary>
        public int? UserId { get; set; }
        public string? SignerName { get; set; }
        /// <summary>المسمى الوظيفي لمن وقّع بالمنصب وقت توقيعه</summary>
        public string? JobTitle { get; set; }
        /// <summary>1 بانتظار، 2 موافق، 3 موافق بملاحظات، 4 مرفوض</summary>
        public int Decision { get; set; }
        public string DecisionName { get; set; } = string.Empty;
        public DateTime? DecidedAt { get; set; }
        public string? Note { get; set; }
        /// <summary>حسم القسم في مخالصته، بعملة العقد</summary>
        public decimal? DeductionAmount { get; set; }
        /// <summary>لصاحبه صورة توقيع محفوظة مع قراره</summary>
        public bool HasSignature { get; set; }

        /// <summary>من يوقّعه الآن (الخطوة الحالية): أسماء من يملك صلاحية المنصب في الفرع، وقائمة فارغة = لا أحد. null لغير ذلك</summary>
        public List<string>? Holders { get; set; }
        /// <summary>جاء دوره وهو توقيعي</summary>
        public bool CanDecide { get; set; }
    }
}
