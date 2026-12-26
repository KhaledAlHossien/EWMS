using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Boqs.Commands.Create
{
    /// <summary>نسخة جديدة بالإدخال المباشر</summary>
    public record CreateSupervisionBoqCommand(int ProjectId, SupervisionBoqFormDto Dto) : IRequest<SupervisionBoqDto>;
}
