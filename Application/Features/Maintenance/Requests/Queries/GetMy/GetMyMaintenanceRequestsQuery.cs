using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.Requests.Queries.GetMy
{
    /// <summary>طلبات الصيانة التي أنا عميلها</summary>
    public record GetMyMaintenanceRequestsQuery : IRequest<List<MyMaintenanceRequestDto>>;
}
