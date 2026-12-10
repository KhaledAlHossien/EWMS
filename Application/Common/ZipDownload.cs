using System.IO.Compression;
using System.Text;
using Application.Interfaces;

namespace Application.Common
{
    /// <summary>ملف داخل أرشيف ZIP يُنزَّل: مساره في الأرشيف ومفتاحه في مجلد المرفقات</summary>
    public sealed record ZipDownloadEntry(string Path, string StorageKey, long Size, DateTime ModifiedAt);

    /// <summary>
    /// أرشيف ZIP يُبنى أثناء الإرسال (2026-12-10): قائمة الملفات فقط، والمحتوى يُقرأ من المجلد ملفاً ملفاً عند الكتابة —
    /// لا شيء في الذاكرة ولا ملف مؤقت مهما كبر المجموع. ReadmeLines تُكتب في «اقرأني.txt» آخر الأرشيف مع الملفات المفقودة.
    /// </summary>
    public sealed class ZipDownload
    {
        public string FileName { get; init; } = "download.zip";
        public List<ZipDownloadEntry> Entries { get; init; } = [];
        public List<string> ReadmeLines { get; init; } = [];
        public long TotalSize => Entries.Sum(e => e.Size);
    }

    /// <summary>كتابة <see cref="ZipDownload"/> إلى تدفق (استجابة HTTP) — غير متزامنة بالكامل (Kestrel يمنع الكتابة المتزامنة)</summary>
    public static class ZipDownloadWriter
    {
        public const string ReadmeName = "اقرأني.txt";

        /// <summary>
        /// يكتب الملفات بلا ضغط (PDF وDWG والصور مضغوطة أصلاً، وإعادة ضغطها تبطئ الخادم بلا فائدة) ويعيد المسارات التي تعذّرت قراءتها
        /// (ملف غير موجود في المجلد): تُذكر في «اقرأني.txt» بدل أن يفشل الأرشيف كله.
        /// </summary>
        public static async Task<List<string>> WriteAsync(ZipDownload download, Stream output, IFileStore files, CancellationToken ct)
        {
            var missing = new List<string>();
            var buffered = new AsyncOutputStream(output);
            await using (var zip = await ZipArchive.CreateAsync(buffered, ZipArchiveMode.Create, leaveOpen: true, entryNameEncoding: null, ct))
            {
                foreach (var file in download.Entries)
                {
                    ct.ThrowIfCancellationRequested();
                    Stream source;
                    try { source = files.OpenRead(file.StorageKey); }
                    catch (KeyNotFoundException) { missing.Add(file.Path); continue; }

                    await using (source)
                    {
                        var entry = zip.CreateEntry(file.Path, CompressionLevel.NoCompression);
                        entry.LastWriteTime = file.ModifiedAt;
                        await using var target = await entry.OpenAsync(ct);
                        await source.CopyToAsync(target, 81920, ct);
                    }
                }

                var readme = new StringBuilder();
                foreach (var line in download.ReadmeLines) readme.AppendLine(line);
                readme.AppendLine($"عدد الملفات: {download.Entries.Count - missing.Count}");
                if (missing.Count > 0)
                {
                    readme.AppendLine();
                    readme.AppendLine("ملفات تعذّرت قراءتها من مجلد المرفقات (غير موجودة) — راجع مدير النظام:");
                    foreach (var path in missing) readme.AppendLine("- " + path);
                }
                var readmeEntry = zip.CreateEntry(ReadmeName, CompressionLevel.Optimal);
                await using var stream = await readmeEntry.OpenAsync(ct);
                // UTF-8 مع BOM كي يفتحه «المفكرة» في ويندوز بالعربية
                var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(readme.ToString())).ToArray();
                await stream.WriteAsync(bytes, ct);
            }
            await buffered.FlushAsync(ct);
            return missing;
        }
    }

    /// <summary>
    /// وسيط بين ZipArchive والاستجابة: ZipArchive في .NET 10 يكتب بعض السجلات الصغيرة متزامناً حتى بواجهته غير المتزامنة
    /// (واصف البيانات بعد كل ملف، ورؤوس قصيرة)، وKestrel يرفض الكتابة المتزامنة. فتُحفظ تلك البايتات القليلة في الذاكرة
    /// وتُرسل مع الكتابة غير المتزامنة التالية أو عند Flush — ومحتوى الملفات نفسه يمر غير متزامن دون تخزين.
    /// </summary>
    public sealed class AsyncOutputStream(Stream inner) : Stream
    {
        private readonly MemoryStream _pending = new();

        /// <summary>أكبر ما احتُفظ به في الذاكرة دفعة واحدة (للاختبار)</summary>
        public long PeakPending { get; private set; }

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            _pending.Write(buffer);
            PeakPending = Math.Max(PeakPending, _pending.Length);
        }

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken ct = default)
        {
            await SendPendingAsync(ct);
            await inner.WriteAsync(buffer, ct);
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken ct) =>
            WriteAsync(buffer.AsMemory(offset, count), ct).AsTask();

        /// <summary>المتزامن لا يرسل شيئاً: ما تجمّع يُرسل مع FlushAsync</summary>
        public override void Flush() { }

        public override async Task FlushAsync(CancellationToken ct)
        {
            await SendPendingAsync(ct);
            await inner.FlushAsync(ct);
        }

        private async Task SendPendingAsync(CancellationToken ct)
        {
            if (_pending.Length == 0) return;
            await inner.WriteAsync(_pending.GetBuffer().AsMemory(0, (int)_pending.Length), ct);
            _pending.SetLength(0);
        }
    }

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
