using MediatR;

namespace Application.Features.VacationTypes.Commands.Delete
{
    public class DeleteVacationTypeCommand : IRequest<Unit>
    {
        public int Id { get; set; }
        public DeleteVacationTypeCommand(int id) => Id = id;
    }
}
