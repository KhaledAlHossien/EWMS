using Application.DTOs.Response.Organization;
using MediatR;

namespace Application.Features.Branches.Queries.GetById
{
    public record GetBranchByIdQuery(int Id) : IRequest<BranchResponseDto>;
}
