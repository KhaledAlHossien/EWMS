using Application.DTOs.Response.Dashboard;
using MediatR;

namespace Application.Features.Dashboard.Queries.GetStudies
{
    /// <summary>لوحة مؤشرات الدراسات (ViewStudyDashboard): دراسات فرع المستخدم، والمؤسسة كلها لنظرة المؤسسة</summary>
    public record GetStudyDashboardQuery : IRequest<StudyDashboardDto>;
}
