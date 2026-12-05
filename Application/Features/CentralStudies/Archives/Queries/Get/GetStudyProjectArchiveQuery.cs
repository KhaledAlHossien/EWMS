using Application.DTOs.Response;
using MediatR;

namespace Application.Features.CentralStudies.Archives.Queries.Get
{
    /// <summary>صفحة الطباعة والأرشفة لمشروع: مخططاته كلها بملفاتها، وزر التأكيد لمكتب الطباعة والأرشفة</summary>
    public record GetStudyProjectArchiveQuery(int ProjectId) : IRequest<StudyProjectArchiveDto>;
}
