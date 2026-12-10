using Application.DTOs.Request;
using Application.DTOs.Response;
using MediatR;

namespace Application.Features.CentralStudies.Lookups.SubBeneficiaries.Commands.Create
{
    public record CreateStudySubBeneficiaryCommand(StudySubBeneficiaryFormDto Dto) : IRequest<StudySubBeneficiaryDto>;
}
