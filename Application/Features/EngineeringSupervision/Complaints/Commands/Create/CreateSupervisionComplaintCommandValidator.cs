using FluentValidation;

namespace Application.Features.EngineeringSupervision.Complaints.Commands.Create
{
    public class CreateSupervisionComplaintCommandValidator : AbstractValidator<CreateSupervisionComplaintCommand>
    {
        public CreateSupervisionComplaintCommandValidator()
        {
            RuleFor(x => x.Dto.TenderId).GreaterThan(0).WithMessage("حدد عملية التعاقد");
            RuleFor(x => x.Dto.ContractorId).GreaterThan(0).WithMessage("اختر المقاول المتظلم");
            RuleFor(x => x.Dto).SetValidator(new SupervisionComplaintFormValidator());
        }
    }
}
