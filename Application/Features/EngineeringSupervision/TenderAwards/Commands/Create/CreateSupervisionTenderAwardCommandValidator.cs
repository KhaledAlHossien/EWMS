using FluentValidation;

namespace Application.Features.EngineeringSupervision.TenderAwards.Commands.Create
{
    public class CreateSupervisionTenderAwardCommandValidator : AbstractValidator<CreateSupervisionTenderAwardCommand>
    {
        public CreateSupervisionTenderAwardCommandValidator()
        {
            RuleFor(x => x.Dto.TenderId).GreaterThan(0).WithMessage("حدد عملية التعاقد");
            RuleFor(x => x.Dto).SetValidator(new SupervisionTenderAwardFormValidator());
        }
    }
}
