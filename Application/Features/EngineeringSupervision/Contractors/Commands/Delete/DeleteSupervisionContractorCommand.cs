using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Commands.Delete
{
    public record DeleteSupervisionContractorCommand(int Id) : IRequest<Unit>;
}
