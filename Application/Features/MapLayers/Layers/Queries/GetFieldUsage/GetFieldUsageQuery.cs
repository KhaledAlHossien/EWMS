using Application.DTOs.Response.MapLayers;
using MediatR;

namespace Application.Features.MapLayers.Layers.Queries.GetFieldUsage
{
    public record GetFieldUsageQuery(int FieldId) : IRequest<FieldUsageDto>;
}
