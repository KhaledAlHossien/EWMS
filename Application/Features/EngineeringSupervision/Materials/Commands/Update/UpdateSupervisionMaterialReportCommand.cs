using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Materials.Commands.Update
{
    public record UpdateSupervisionMaterialReportCommand(int Id, SupervisionMaterialReportFormDto Dto) : IRequest<SupervisionMaterialReportDto>;
}
