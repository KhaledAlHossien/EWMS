using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.OpenFinancial
{
    public record OpenSupervisionTenderFinancialCommand(int Id, SupervisionStepDto Dto) : IRequest<SupervisionTenderDto>;
}
