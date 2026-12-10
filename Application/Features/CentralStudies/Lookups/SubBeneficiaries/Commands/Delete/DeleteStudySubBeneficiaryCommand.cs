using MediatR;

namespace Application.Features.CentralStudies.Lookups.SubBeneficiaries.Commands.Delete
{
    public record DeleteStudySubBeneficiaryCommand(int Id) : IRequest<Unit>;
}
