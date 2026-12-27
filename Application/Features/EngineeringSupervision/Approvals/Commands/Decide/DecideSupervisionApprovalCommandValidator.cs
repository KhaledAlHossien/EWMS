using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Approvals.Commands.Decide
{
    public class DecideSupervisionApprovalCommandValidator : AbstractValidator<DecideSupervisionApprovalCommand>
    {
        public DecideSupervisionApprovalCommandValidator()
        {
            RuleFor(x => x.Dto.Decision)
                .Must(v => (SupervisionApprovalDecision)v is SupervisionApprovalDecision.Approved or SupervisionApprovalDecision.ApprovedWithNotes or SupervisionApprovalDecision.Rejected)
                .WithMessage("اختر قرارك: موافق، أو موافق بملاحظات، أو مرفوض");
            RuleFor(x => x.Dto.Note)
                .Must(note => !string.IsNullOrWhiteSpace(note)).WithMessage("اكتب ملاحظاتك")
                .When(x => x.Dto.Decision == (int)SupervisionApprovalDecision.ApprovedWithNotes);
            RuleFor(x => x.Dto.Note)
                .Must(note => !string.IsNullOrWhiteSpace(note)).WithMessage("اكتب سبب الرفض")
                .When(x => x.Dto.Decision == (int)SupervisionApprovalDecision.Rejected);
            RuleFor(x => x.Dto.Note).MaximumLength(1000).WithMessage("الملاحظة حتى 1000 حرف");
            RuleFor(x => x.Dto.DeductionAmount)
                .InclusiveBetween(0, SupervisionItemRules.MaxAmount).WithMessage("قيمة الحسم رقم موجب ضمن الحد المسموح")
                .PrecisionScale(18, 2, true).WithMessage("قيمة الحسم بمنزلتين عشريتين على الأكثر");
        }
    }
}
