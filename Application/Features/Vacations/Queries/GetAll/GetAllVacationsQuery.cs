using Application.DTOs.Response.Vacations;
using MediatR;

namespace Application.Features.Vacations.Queries.GetAll
{
    public class GetAllVacationsQuery : IRequest<List<VacationResponseDto>> { }
}
