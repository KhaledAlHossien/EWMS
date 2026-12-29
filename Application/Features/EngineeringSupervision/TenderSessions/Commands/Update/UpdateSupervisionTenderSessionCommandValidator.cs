using FluentValidation;

namespace Application.Features.EngineeringSupervision.TenderSessions.Commands.Update
{
    public class UpdateSupervisionTenderSessionCommandValidator : AbstractValidator<UpdateSupervisionTenderSessionCommand>
    {
        public UpdateSupervisionTenderSessionCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionTenderSessionFormValidator());
    }
}
