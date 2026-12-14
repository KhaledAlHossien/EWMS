using Application.DTOs.Response.MapLayers;
using MediatR;

namespace Application.Features.MapLayers.Layers.Commands.RestoreField
{
    public record RestoreMapLayerFieldCommand(int FieldId) : IRequest<MapLayerDefinitionDto>;
}
