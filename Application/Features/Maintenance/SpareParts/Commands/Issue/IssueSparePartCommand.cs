using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.SpareParts.Commands.Issue
{
    public record IssueSparePartCommand(int RequestId, IssueSparePartDto Dto) : IRequest<RequestPartsDto>;
}
