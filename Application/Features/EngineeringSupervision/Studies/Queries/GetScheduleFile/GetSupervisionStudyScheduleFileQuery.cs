using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Studies.Queries.GetScheduleFile
{
    /// <summary>Kind: 1 PDF، 2 XML</summary>
    public record GetSupervisionStudyScheduleFileQuery(int ProjectId, int Kind) : IRequest<SupervisionFileDto>;
}
