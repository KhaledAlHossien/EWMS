using Application.DTOs.Request.MapLayers;
using Application.DTOs.Response.MapLayers;
using MediatR;

namespace Application.Features.MapLayers.Layers.Commands.Update
{
    public record UpdateMapLayerCommand(int Id, MapLayerRequestDto Dto) : IRequest<MapLayerDefinitionDto>;
}
