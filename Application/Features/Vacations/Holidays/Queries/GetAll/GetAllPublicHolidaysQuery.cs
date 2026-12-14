using Application.DTOs.Response.Vacations;
using MediatR;

namespace Application.Features.Vacations.Holidays.Queries.GetAll
{
    public record GetAllPublicHolidaysQuery(int? Year) : IRequest<List<PublicHolidayResponseDto>>;
}
