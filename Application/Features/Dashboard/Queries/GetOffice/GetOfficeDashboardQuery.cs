using Application.DTOs.Response.Dashboard;
using MediatR;

namespace Application.Features.Dashboard.Queries.GetOffice
{
    public record GetOfficeDashboardQuery(int? OfficeId) : IRequest<OfficeDashboardDto>;
}
