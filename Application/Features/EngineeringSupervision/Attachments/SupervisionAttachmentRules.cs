using System.Text;
using Application.Features.MapLayers;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Attachments
{
    public static class SupervisionAttachmentRules
    {
        /// <summary>لا سقف لحجم الملف (المساحة الحرة في المجلد هي الحد)؛ العدد لكل سجل محدود كي تبقى القوائم معقولة</summary>
        public const int MaxFilesPerOwner = 100;
        public const int MaxCaptionLength = 300;
        public const string LastScan = "هذه آخر صورة موقّعة لوثيقة مؤرشفة — أعد الوثيقة إلى مسودة بسبب لاستبدالها";
        public const string LastStudy = "هذه آخر دراسة تبريرية لأمر التغيير — ارفع البديلة أولاً، أو أعد الأمر إلى مسودة";

        /// <summary>كمرفقات الدراسات، ومعها ملفات الخرائط والفيديو (العمل ميداني)</summary>
        public static readonly string[] AllowedKinds = ["images", "pdf", "office", "cad", "text", "archives", "maps", "media"];

        public static readonly SupervisionEntityType[] Owners =
        [
            SupervisionEntityType.Project, SupervisionEntityType.Contract, SupervisionEntityType.Contractor, SupervisionEntityType.Guarantee,
            SupervisionEntityType.Document, SupervisionEntityType.Tender, SupervisionEntityType.Bid
        ];

        /// <summary>علامات صور HEIF في صندوق ftyp (heic: هواتف آيفون، وmif1/msf1: الحاوية العامة)</summary>
        private static readonly string[] HeifBrands = ["heic", "heix", "heim", "heis", "hevc", "hevx", "mif1", "msf1"];

        /// <summary>
        /// النوع من محتوى الملف بقواعد النظام المشتركة، وتزيد عليها هنا وحدها صور HEIC: تحفظها هواتف آيفون افتراضياً وتخرج بها
        /// الكوادر إلى المواقع. المتصفحات لا تعرضها فتُنزَّل. null = صيغة غير مسموحة.
        /// </summary>
        public static MapFileRules.Detected? Detect(Stream content, string fileName)
        {
            if (MapFileRules.Detect(content, fileName) is { } detected) return detected.Kinds.Any(AllowedKinds.Contains) ? detected : null;
            return IsHeif(content, fileName) ? new("image/heic", ["images"]) : null;
        }

        private static bool IsHeif(Stream content, string fileName)
        {
            if (Path.GetExtension(fileName).ToLowerInvariant() is not (".heic" or ".heif") || content.Length < 12) return false;
            var head = new byte[12];
            content.Position = 0;
            content.ReadExactly(head);
            return head.AsSpan(4, 4).SequenceEqual("ftyp"u8) && HeifBrands.Contains(Encoding.ASCII.GetString(head, 8, 4));
        }

        public static string Unsupported() => $"صيغة الملف غير مسموحة — المسموح: {MapFileRules.KindLabels(AllowedKinds)}، وصور آيفون (HEIC)";
    }
}
