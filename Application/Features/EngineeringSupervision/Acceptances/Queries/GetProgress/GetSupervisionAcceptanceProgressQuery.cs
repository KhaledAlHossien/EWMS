using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Acceptances.Queries.GetProgress
{
    /// <summary>خطوات الاستلام في عقد وأين وصلت كل منها</summary>
    public record GetSupervisionAcceptanceProgressQuery(int ContractId) : IRequest<SupervisionAcceptanceProgressDto>;
}
