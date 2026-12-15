using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Queries.GetFile
{
    /// <summary>ملف من الجدول الزمني لتنفيذ المشروع: Kind 1 PDF (يُعرض داخل الصفحة)، 2 XML (يُنزَّل)</summary>
    public record GetStudyScheduleFileQuery(int ProjectId, int Kind) : IRequest<StudyAttachmentContentDto>;
}
