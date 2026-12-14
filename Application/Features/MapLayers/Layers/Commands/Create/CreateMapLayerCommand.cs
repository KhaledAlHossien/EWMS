using Application.DTOs.Request.MapLayers;
using Application.DTOs.Response.MapLayers;
using MediatR;

namespace Application.Features.MapLayers.Layers.Commands.Create
{
    public record CreateMapLayerCommand(MapLayerRequestDto Dto) : IRequest<MapLayerDefinitionDto>;
}
