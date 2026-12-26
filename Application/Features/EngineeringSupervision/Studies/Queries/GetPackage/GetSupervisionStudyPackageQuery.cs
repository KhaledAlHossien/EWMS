using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Studies.Queries.GetPackage
{
    /// <summary>ملف الدراسة لمشروع إشراف (ProjectId = رقم مشروع الإشراف)</summary>
    public record GetSupervisionStudyPackageQuery(int ProjectId) : IRequest<SupervisionStudyPackageDto>;
}
