using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Lookups.Queries.GetEmployees
{
    public record GetSupervisionEmployeesQuery(int? BranchId) : IRequest<List<SupervisionEmployeeDto>>;
}
