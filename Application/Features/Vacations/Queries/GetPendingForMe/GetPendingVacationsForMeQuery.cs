using Application.DTOs.Response.Vacations;
using MediatR;

namespace Application.Features.Vacations.Queries.GetPendingForMe
{
    public class GetPendingVacationsForMeQuery
        : IRequest<List<VacationResponseDto>>
    { }
}
