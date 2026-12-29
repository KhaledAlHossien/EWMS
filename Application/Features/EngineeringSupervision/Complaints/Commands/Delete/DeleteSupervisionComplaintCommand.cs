using MediatR;

namespace Application.Features.EngineeringSupervision.Complaints.Commands.Delete
{
    public record DeleteSupervisionComplaintCommand(int Id) : IRequest<Unit>;
}
