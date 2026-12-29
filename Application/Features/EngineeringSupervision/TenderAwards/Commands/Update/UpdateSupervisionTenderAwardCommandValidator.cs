using FluentValidation;

namespace Application.Features.EngineeringSupervision.TenderAwards.Commands.Update
{
    public class UpdateSupervisionTenderAwardCommandValidator : AbstractValidator<UpdateSupervisionTenderAwardCommand>
    {
        public UpdateSupervisionTenderAwardCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionTenderAwardFormValidator());
    }
}
