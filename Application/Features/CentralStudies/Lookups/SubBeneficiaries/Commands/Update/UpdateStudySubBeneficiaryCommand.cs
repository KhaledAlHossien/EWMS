using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Lookups.SubBeneficiaries.Commands.Update
{
    public record UpdateStudySubBeneficiaryCommand(int Id, StudySubBeneficiaryFormDto Dto) : IRequest<StudySubBeneficiaryDto>;
}
