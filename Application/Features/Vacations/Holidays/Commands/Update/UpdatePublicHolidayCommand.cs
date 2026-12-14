using Application.DTOs.Request.Vacations;
using Application.DTOs.Response.Vacations;
using MediatR;

namespace Application.Features.Vacations.Holidays.Commands.Update
{
    public record UpdatePublicHolidayCommand(int Id, PublicHolidayRequestDto Dto) : IRequest<PublicHolidayResponseDto>;
}
