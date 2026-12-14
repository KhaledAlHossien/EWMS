using Application.DTOs.Request.MapLayers;
using Application.DTOs.Response.MapLayers;
using MediatR;

namespace Application.Features.MapLayers.Entries.Commands.Create
{
    public record CreateMapEntryCommand(MapEntryRequestDto Dto) : IRequest<MapEntryDto>;
}
