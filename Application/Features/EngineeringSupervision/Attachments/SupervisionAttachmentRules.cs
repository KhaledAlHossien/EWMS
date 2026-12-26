using Application.Features.MapLayers;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Attachments
{
    public static class SupervisionAttachmentRules
    {
        /// <summary>لا سقف لحجم الملف (المساحة الحرة في المجلد هي الحد)؛ العدد لكل سجل محدود كي تبقى القوائم معقولة</summary>
        public const int MaxFilesPerOwner = 100;
        public const int MaxCaptionLength = 300;

        /// <summary>كمرفقات الدراسات، ومعها ملفات الخرائط والفيديو (العمل ميداني)</summary>
        public static readonly string[] AllowedKinds = ["images", "pdf", "office", "cad", "text", "archives", "maps", "media"];

        public static readonly SupervisionEntityType[] Owners =
        [
            SupervisionEntityType.Project, SupervisionEntityType.Contract, SupervisionEntityType.Contractor, SupervisionEntityType.Guarantee
        ];

        /// <summary>رفض صيغة غير مدعومة. صور HEIC هي ما تحفظه هواتف آيفون افتراضياً، فتُذكر بحلّها</summary>
        public static string Unsupported(string fileName) =>
            Path.GetExtension(fileName).ToLowerInvariant() is ".heic" or ".heif"
                ? "صور HEIC (من هواتف آيفون) غير مدعومة — حوّلها إلى JPG ثم ارفعها"
                : $"صيغة الملف غير مسموحة — المسموح: {MapFileRules.KindLabels(AllowedKinds)}";
    }
}
