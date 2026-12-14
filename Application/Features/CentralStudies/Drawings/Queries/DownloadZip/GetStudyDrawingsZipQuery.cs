using Application.Common;
using Application.Interfaces.Common;
using MediatR;

namespace Application.Features.CentralStudies.Drawings.Queries.DownloadZip
{
    /// <summary>
    /// قائمة أرشيف ZIP لمخططات المشروع من رابط تنزيل (<see cref="DownloadTicket"/>): المشروع والنوع من الرمز لا من العنوان،
    /// والحدّ يُفحص من جديد بصلاحيات المستخدم الآن. يُسجَّل التنزيل في سجل الدراسة.
    /// </summary>
    public record GetStudyDrawingsZipQuery(DownloadTicket Ticket) : IRequest<ZipDownload>;
}
