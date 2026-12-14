using Application.DTOs.Request.Organization;
using Application.DTOs.Response.Organization;
using MediatR;

namespace Application.Features.Branches.Commands.Update
{
    public record UpdateBranchCommand(int Id, UpdateBranchRequestDto BranchDto) : IRequest<BranchResponseDto>;
}
