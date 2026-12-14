using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using MediatR;

namespace Application.Features.CentralStudies.Requests.Queries.Search
{
    // طلب تجهيز دراسة تكاليف — جذر السلسلة. حدّ كل الصلاحيات: طلبات فرعه (والمؤسسة كلها لنظرة المؤسسة).
    // التسجيل النهائي (Submit) يجعله معتمداً مباشرة (لا تواقيع على الطلب)، فيُصدَر له تكليف.
    public record SearchStudyRequestsQuery(StudyDocumentFilterDto Filter) : IRequest<PagedResultDto<StudyRequestDto>>;
}
