using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Lookups.SubBeneficiaries.Commands.Create
{
    public record CreateStudySubBeneficiaryCommand(StudySubBeneficiaryFormDto Dto) : IRequest<StudySubBeneficiaryDto>;
}
