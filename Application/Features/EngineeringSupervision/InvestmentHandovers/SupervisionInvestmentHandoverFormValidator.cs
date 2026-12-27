using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers
{
    public class SupervisionInvestmentHandoverFormValidator : AbstractValidator<SupervisionInvestmentHandoverFormDto>
    {
        public SupervisionInvestmentHandoverFormValidator()
        {
            Include(new SupervisionDocumentHeaderValidator());
            RuleFor(x => x.Works).NotEmpty().WithMessage("اكتب الأعمال المسلَّمة، كل عمل في سطر").MaximumLength(8000).WithMessage("بيان الأعمال المسلَّمة بحد أقصى 8000 حرف");
            RuleFor(x => x.Condition).MaximumLength(4000).WithMessage("الملاحظات وحالة الأعمال بحد أقصى 4000 حرف");
            RuleFor(x => x.DelivererName).MaximumLength(150).WithMessage("اسم المسلّم بحد أقصى 150 حرفاً");
            RuleFor(x => x.DelivererTitle).MaximumLength(150).WithMessage("صفة المسلّم بحد أقصى 150 حرفاً");
            RuleFor(x => x.ReceiverName).MaximumLength(150).WithMessage("اسم المستلم بحد أقصى 150 حرفاً");
            RuleFor(x => x.ReceiverTitle).MaximumLength(150).WithMessage("صفة المستلم بحد أقصى 150 حرفاً");
        }
    }
}
