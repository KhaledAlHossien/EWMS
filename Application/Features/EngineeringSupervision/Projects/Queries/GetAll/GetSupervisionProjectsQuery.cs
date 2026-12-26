using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Projects.Queries.GetAll
{
    public record GetSupervisionProjectsQuery(SupervisionProjectFilterDto Filter) : IRequest<PagedResultDto<SupervisionProjectDto>>;
}
