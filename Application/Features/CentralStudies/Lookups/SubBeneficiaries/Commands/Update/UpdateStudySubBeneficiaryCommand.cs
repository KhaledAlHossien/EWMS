using Application.DTOs.Request;
using Application.DTOs.Response;
using MediatR;

namespace Application.Features.CentralStudies.Lookups.SubBeneficiaries.Commands.Update
{
    public record UpdateStudySubBeneficiaryCommand(int Id, StudySubBeneficiaryFormDto Dto) : IRequest<StudySubBeneficiaryDto>;
}
