using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Complaints.Queries.GetAll
{
    public record GetSupervisionComplaintsQuery(SupervisionComplaintFilterDto Filter) : IRequest<PagedResultDto<SupervisionComplaintDto>>;
}
