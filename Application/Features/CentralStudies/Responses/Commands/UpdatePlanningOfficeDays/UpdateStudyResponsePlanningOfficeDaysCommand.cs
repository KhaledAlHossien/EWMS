using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Responses.Commands.UpdatePlanningOfficeDays
{
    /// <summary>مدة إعداد الدراسة بتقدير مكتب التخطيط (2026-12-10): حقل منفصل عن مدة جزء التخطيط، يضعه مكتب التخطيط وحده</summary>
    public record UpdateStudyResponsePlanningOfficeDaysCommand(int Id, StudyResponsePlanningOfficeDaysFormDto Dto) : IRequest<StudyResponseDto>;
}
