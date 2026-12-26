using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contractors.Commands.ChangeStatus
{
    public class ChangeSupervisionContractorStatusCommandValidator : AbstractValidator<ChangeSupervisionContractorStatusCommand>
    {
        public ChangeSupervisionContractorStatusCommandValidator()
        {
            RuleFor(x => x.Dto.Status).Must(v => Enum.IsDefined((SupervisionContractorStatus)v)).WithMessage("اختر الحالة: نشط أو موقوف أو محروم من التعاقد");
            RuleFor(x => x.Dto.Reason).Must(v => !string.IsNullOrWhiteSpace(v))
                .When(x => x.Dto.Status != (int)SupervisionContractorStatus.Active).WithMessage("اكتب سبب الإيقاف أو الحرمان")
                .MaximumLength(500).WithMessage("السبب بحد أقصى 500 حرف");
            RuleFor(x => x.Dto.DecisionNumber).MaximumLength(50).WithMessage("رقم القرار بحد أقصى 50 حرفاً");
            RuleFor(x => x.Dto.Until).Must(v => v == null || v.Value.Date >= DateTime.Today)
                .When(x => x.Dto.Status != (int)SupervisionContractorStatus.Active).WithMessage("آخر يوم في المدة لا يكون ماضياً — اتركه فارغاً إن كانت حتى إشعار آخر");
        }
    }
}
