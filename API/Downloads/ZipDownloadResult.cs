using System.Net.Http.Headers;
using Application.Common;
using Application.Interfaces.Common;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

namespace API.Downloads
{
    /// <summary>
    /// يكتب أرشيف ZIP مباشرة في الاستجابة أثناء قراءة الملفات من المجلد (<see cref="ZipDownloadWriter"/>): لا ذاكرة ولا ملف مؤقت مهما كبر.
    /// الحجم غير معروف مسبقاً فلا Content-Length ولا استئناف. خطأ بعد بدء الإرسال لا يمكن تحويله إلى رسالة، فيُقطع الاتصال
    /// كي يرى المتصفح تنزيلاً فاشلاً بدل ملف تالف.
    /// </summary>
    public sealed class ZipDownloadResult(ZipDownload download) : IActionResult
    {
        public async Task ExecuteResultAsync(ActionContext context)
        {
            var http = context.HttpContext;
            var response = http.Response;
            var files = http.RequestServices.GetRequiredService<IFileStore>();
            var logger = http.RequestServices.GetRequiredService<ILogger<ZipDownloadResult>>();

            response.StatusCode = StatusCodes.Status200OK;
            response.ContentType = "application/zip";
            response.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
            {
                FileName = "drawings.zip",   // للمتصفحات القديمة؛ الاسم العربي في filename*
                FileNameStar = download.FileName
            }.ToString();
            response.Headers.CacheControl = "no-store";
            response.Headers["X-Content-Type-Options"] = "nosniff";
            http.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();

            try
            {
                var missing = await ZipDownloadWriter.WriteAsync(download, response.Body, files, http.RequestAborted);
                if (missing.Count > 0)
                    logger.LogWarning("ZIP {File}: {Count} ملف غير موجود في مجلد المرفقات", download.FileName, missing.Count);
            }
            catch (OperationCanceledException) when (http.RequestAborted.IsCancellationRequested)
            {
                // أغلق المستخدم الصفحة أو ألغى التنزيل
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "تعذّر إكمال أرشيف {File}", download.FileName);
                http.Abort();
            }
        }
    }
}
