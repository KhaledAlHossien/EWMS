using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Update
{
    public class UpdateSupervisionTenderCommandValidator : AbstractValidator<UpdateSupervisionTenderCommand>
    {
        public UpdateSupervisionTenderCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionTenderFormValidator());
    }
}
