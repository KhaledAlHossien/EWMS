using Application.DTOs.Response.Organization;
using MediatR;

namespace Application.Features.Branches.Queries.GetAll
{
    public record GetAllBranchesQuery : IRequest<List<BranchResponseDto>>;
}
