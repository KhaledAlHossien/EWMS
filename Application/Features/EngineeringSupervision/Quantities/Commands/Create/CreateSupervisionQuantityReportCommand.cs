using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Commands.Create
{
    public record CreateSupervisionQuantityReportCommand(SupervisionQuantityReportFormDto Dto) : IRequest<SupervisionQuantityReportDto>;
}
