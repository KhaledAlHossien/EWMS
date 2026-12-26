using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Settings.Queries.Get
{
    public record GetSupervisionSettingsQuery(int? BranchId) : IRequest<SupervisionSettingsDto>;
}
