using Application.DTOs.Request.Organization;
using Application.DTOs.Response.Organization;
using MediatR;

namespace Application.Features.Offices.Commands.Create
{
    public record CreateOfficeCommand(CreateOfficeRequestDto OfficeDto)
        : IRequest<OfficeResponseDto>;
}
