using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Queries.Search
{
    // المشروع — واحد لكل أمر بدء معتمد. يُنشأ بمراحله من أنواع المراحل الفعّالة (المرتبطة بمستند تُنشأ مغلقة من تواريخه)،
    // ويُضاف القسم المختص قسماً مشاركاً. تسليمه يوقّعه إدارة المشاريع ثم رئيس الفرع (الفرع الجغرافي: التنسيق والارتباط أولاً). حدّ الصلاحيات: مشاريع فرعه.
    public record SearchStudyProjectsQuery(StudyDocumentFilterDto Filter) : IRequest<PagedResultDto<StudyProjectDto>>;
}
