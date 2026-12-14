using Application.DTOs.Request.Organization;
using Application.DTOs.Response.Organization;
using MediatR;

namespace Application.Features.Branches.Commands.Create
{
    public record CreateBranchCommand(CreateBranchRequestDto BranchDto) : IRequest<BranchResponseDto>;
}
