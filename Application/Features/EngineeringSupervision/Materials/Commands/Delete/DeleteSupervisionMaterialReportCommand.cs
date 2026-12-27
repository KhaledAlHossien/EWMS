using MediatR;

namespace Application.Features.EngineeringSupervision.Materials.Commands.Delete
{
    public record DeleteSupervisionMaterialReportCommand(int Id) : IRequest<Unit>;
}
