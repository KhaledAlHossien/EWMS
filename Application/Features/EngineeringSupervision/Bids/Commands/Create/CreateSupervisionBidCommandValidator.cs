using FluentValidation;

namespace Application.Features.EngineeringSupervision.Bids.Commands.Create
{
    public class CreateSupervisionBidCommandValidator : AbstractValidator<CreateSupervisionBidCommand>
    {
        public CreateSupervisionBidCommandValidator()
        {
            RuleFor(x => x.Dto.TenderId).GreaterThan(0).WithMessage("حدد عملية التعاقد");
            RuleFor(x => x.Dto).SetValidator(new SupervisionBidFormValidator());
        }
    }
}
