using Application.DTOs.Request.Vacations;
using MediatR;

namespace Application.Features.Vacations.Commands.Approve
{
    public class ApproveVacationCommand : IRequest<Unit>
    {
        public int VacationId { get; set; }
        public ApproveVacationRequestDto Dto { get; set; }

        public ApproveVacationCommand(int vacationId, ApproveVacationRequestDto dto)
        {
            VacationId = vacationId;
            Dto = dto;
        }
    }
}
