using FluentValidation;

namespace Application.Features.EngineeringSupervision.TenderSessions.Commands.Create
{
    public class CreateSupervisionTenderSessionCommandValidator : AbstractValidator<CreateSupervisionTenderSessionCommand>
    {
        public CreateSupervisionTenderSessionCommandValidator()
        {
            RuleFor(x => x.Dto.TenderId).GreaterThan(0).WithMessage("حدد عملية التعاقد");
            RuleFor(x => x.Dto).SetValidator(new SupervisionTenderSessionFormValidator());
        }
    }
}
