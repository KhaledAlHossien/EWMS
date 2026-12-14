using Application.DTOs.Request.Organization;
using Application.DTOs.Response.Organization;
using MediatR;

namespace Application.Features.Offices.Commands.Update
{
    public record UpdateOfficeCommand(int Id, UpdateOfficeRequestDto OfficeDto)
        : IRequest<OfficeResponseDto>;
}
