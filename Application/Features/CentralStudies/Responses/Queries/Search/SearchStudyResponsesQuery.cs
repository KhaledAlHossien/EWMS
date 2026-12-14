using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using MediatR;

namespace Application.Features.CentralStudies.Responses.Queries.Search
{
    // إشعار الرد على التكليف — رد واحد لكل تكليف معتمد ولا يُعاد. يوقّعه القسم المتابع ثم التخطيط وإدارة المشاريع ثم رئيس الفرع (قبل الديوان).
    // أجزاؤه تُزامن مع النموذج في كل حفظ (المباني بنوعها، الكادر باختصاصه، والبنود تُستبدل).
    public record SearchStudyResponsesQuery(StudyDocumentFilterDto Filter) : IRequest<PagedResultDto<StudyResponseDto>>;
}
