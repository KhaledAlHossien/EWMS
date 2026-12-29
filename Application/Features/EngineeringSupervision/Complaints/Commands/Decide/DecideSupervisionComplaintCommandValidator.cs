using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Complaints.Commands.Decide
{
    public class DecideSupervisionComplaintCommandValidator : AbstractValidator<DecideSupervisionComplaintCommand>
    {
        public DecideSupervisionComplaintCommandValidator()
        {
            RuleFor(x => x.Dto.Decision).Must(v => Enum.IsDefined((SupervisionComplaintDecision)v)).WithMessage("اختر القرار: مقبول أو مرفوض");
            RuleFor(x => x.Dto.Note).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("اكتب نص القرار (أو سبب التراجع عنه)").MaximumLength(1000).WithMessage("نص القرار بحد أقصى 1000 حرف");
            RuleFor(x => x.Dto.DecidedAt).Must((x, v) => v != null || x.Dto.Decision == (int)SupervisionComplaintDecision.Pending).WithMessage("تاريخ القرار مطلوب")
                .Must(v => v == null || v.Value.Date <= DateTime.Today).WithMessage("تاريخ القرار لا يكون في المستقبل");
        }
    }
}
