using Application.DTOs.Response.Common;
using MediatR;

namespace Application.Features.CentralStudies.Drawings.Queries.ZipLink
{
    /// <summary>
    /// رابط تنزيل كل مخططات المشروع بملف ZIP (اختيارياً نوع واحد): يُفحص الحدّ ووجود الملفات هنا فتظهر رسالة الخطأ في الصفحة،
    /// ثم يُنزَّل الملف بالتنقل إلى الرابط (StudyDownloads/DrawingsZip) خلال دقيقتين.
    /// </summary>
    public record GetStudyDrawingsZipLinkQuery(int ProjectId, int? Kind) : IRequest<DownloadLinkDto>;
}
