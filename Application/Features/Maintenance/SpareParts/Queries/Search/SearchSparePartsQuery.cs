using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.SpareParts.Queries.Search
{
    public record SearchSparePartsQuery(SparePartFilterDto Filter) : IRequest<PagedResultDto<SparePartResponseDto>>;
}
