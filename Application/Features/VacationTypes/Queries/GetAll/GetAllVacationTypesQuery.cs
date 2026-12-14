using Application.DTOs.Response.Vacations;
using MediatR;

namespace Application.Features.VacationTypes.Queries.GetAll
{
    public class GetAllVacationTypesQuery : IRequest<List<VacationTypeResponseDto>> { }
}
