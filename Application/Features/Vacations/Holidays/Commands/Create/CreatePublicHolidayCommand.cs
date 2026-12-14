using Application.DTOs.Request.Vacations;
using Application.DTOs.Response.Vacations;
using MediatR;

namespace Application.Features.Vacations.Holidays.Commands.Create
{
    public record CreatePublicHolidayCommand(PublicHolidayRequestDto Dto) : IRequest<PublicHolidayResponseDto>;
}
