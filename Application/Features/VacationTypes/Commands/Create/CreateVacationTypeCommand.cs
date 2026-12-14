using Application.DTOs.Request.Vacations;
using Application.DTOs.Response.Vacations;
using MediatR;

namespace Application.Features.VacationTypes.Commands.Create
{
    public class CreateVacationTypeCommand : IRequest<VacationTypeResponseDto>
    {
        public CreateVacationTypeRequestDto VacationTypeDto { get; set; }

        public CreateVacationTypeCommand(CreateVacationTypeRequestDto dto)
        {
            VacationTypeDto = dto;
        }
    }
}
