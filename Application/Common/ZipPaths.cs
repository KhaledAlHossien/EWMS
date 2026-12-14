namespace Application.Common
{
    /// <summary>أسماء آمنة داخل أرشيف: بلا محارف ممنوعة في ويندوز، وبلا تكرار</summary>
    public sealed class ZipPaths
    {
        private const int MaxSegment = 80;
        private readonly HashSet<string> _used = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>جزء مسار (مجلد أو اسم ملف): المحارف الممنوعة ومحارف التحكم تصبح «_»، والنقاط والمسافات في الطرفين تُحذف</summary>
        public static string Segment(string? text, string fallback = "_")
        {
            var invalid = "\\/:*?\"<>|";
            var chars = (text ?? string.Empty).Select(c => char.IsControl(c) || invalid.Contains(c) ? '_' : c).ToArray();
            var value = new string(chars).Trim().Trim('.', ' ');
            if (value.Length == 0) value = fallback;
            if (value.Length <= MaxSegment) return value;
            var ext = Path.GetExtension(value);
            return ext.Length is > 0 and <= 10 ? value[..(MaxSegment - ext.Length)].TrimEnd() + ext : value[..MaxSegment].TrimEnd();
        }

        /// <summary>المسار نفسه إن لم يُستعمل، وإلا «اسم (2).ext» …</summary>
        public string Unique(string path)
        {
            if (_used.Add(path)) return path;
            var slash = path.LastIndexOf('/');
            var folder = slash >= 0 ? path[..(slash + 1)] : string.Empty;
            var name = path[(slash + 1)..];
            var ext = Path.GetExtension(name);
            var stem = name[..^ext.Length];
            for (var n = 2; ; n++)
            {
                var candidate = $"{folder}{stem} ({n}){ext}";
                if (_used.Add(candidate)) return candidate;
            }
        }
    }
}
