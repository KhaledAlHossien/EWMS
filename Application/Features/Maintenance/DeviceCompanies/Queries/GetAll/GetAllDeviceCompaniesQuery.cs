using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.DeviceCompanies.Queries.GetAll
{
    public record GetAllDeviceCompaniesQuery : IRequest<List<DeviceCompanyResponseDto>>;
}
