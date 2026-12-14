using MediatR;

namespace Application.Features.Vacations.Commands.Cancel
{
    public class CancelVacationCommand : IRequest<Unit>
    {
        public int VacationId { get; set; }
        public CancelVacationCommand(int id) => VacationId = id;
    }
}
