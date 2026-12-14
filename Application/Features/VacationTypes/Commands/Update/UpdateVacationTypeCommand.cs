using Application.DTOs.Request.Vacations;
using Application.DTOs.Response.Vacations;
using MediatR;

namespace Application.Features.VacationTypes.Commands.Update
{
    public class UpdateVacationTypeCommand : IRequest<VacationTypeResponseDto>
    {
        public int Id { get; set; }
        public UpdateVacationTypeRequestDto VacationTypeDto { get; set; }

        public UpdateVacationTypeCommand(int id, UpdateVacationTypeRequestDto dto)
        {
            Id = id;
            VacationTypeDto = dto;
        }
    }
}
