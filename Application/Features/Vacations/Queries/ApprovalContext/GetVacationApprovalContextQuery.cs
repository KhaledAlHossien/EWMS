using Application.DTOs.Response.Vacations;
using MediatR;

namespace Application.Features.Vacations.Queries.ApprovalContext
{
    public record GetVacationApprovalContextQuery(int Id) : IRequest<VacationApprovalContextDto>;
}
