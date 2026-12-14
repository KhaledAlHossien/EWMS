using System.IO.Compression;
using System.Text;
using Application.Interfaces.Common;

namespace Application.Common
{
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
}
