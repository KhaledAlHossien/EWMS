using Application.DTOs.Request.MapLayers;
using Application.DTOs.Response.MapLayers;
using MediatR;

namespace Application.Features.MapLayers.Entries.Commands.Update
{
    public record UpdateMapEntryCommand(int Id, MapEntryRequestDto Dto) : IRequest<MapEntryDto>;
}
