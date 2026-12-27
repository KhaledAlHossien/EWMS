using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Commands.Update
{
    public record UpdateSupervisionQuantityReportCommand(int Id, SupervisionQuantityReportFormDto Dto) : IRequest<SupervisionQuantityReportDto>;
}
