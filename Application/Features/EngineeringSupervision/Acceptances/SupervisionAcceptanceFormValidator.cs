using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Acceptances
{
    public class SupervisionAcceptanceFormValidator : AbstractValidator<SupervisionAcceptanceFormDto>
    {
        public SupervisionAcceptanceFormValidator()
        {
            Include(new SupervisionDocumentHeaderValidator());
            RuleFor(x => x.InspectionDate).Must(v => v != default).WithMessage("يوم كشف اللجنة مطلوب")
                .Must(v => v.Date <= DateTime.Today).WithMessage("يوم كشف اللجنة لا يكون في المستقبل");
            RuleFor(x => x.Result).Must(v => Enum.IsDefined((SupervisionAcceptanceResult)v)).WithMessage("اختر قرار اللجنة: مقبول، أو مقبول بملاحظات، أو مرفوض");
            RuleFor(x => x.CommitteeNotes).MaximumLength(4000).WithMessage("ملاحظات اللجنة بحد أقصى 4000 حرف");
            RuleFor(x => x.CommitteeNotes).NotEmpty().When(x => x.Result is (int)SupervisionAcceptanceResult.AcceptedWithNotes or (int)SupervisionAcceptanceResult.Rejected)
                .WithMessage("اكتب ملاحظات اللجنة مع القبول بملاحظات أو الرفض");
            RuleFor(x => x.ContractorSignerName).MaximumLength(150).WithMessage("اسم المقاول بحد أقصى 150 حرفاً");
            RuleFor(x => x.OwnerDelegateName).MaximumLength(150).WithMessage("اسم مندوب الجهة المالكة بحد أقصى 150 حرفاً");
            RuleFor(x => x.ClaimNumber).MaximumLength(50).WithMessage("رقم كتاب المطالبة بحد أقصى 50 حرفاً");
            RuleFor(x => x.ClaimDate).Must(v => v == null || v.Value.Date <= DateTime.Today).WithMessage("تاريخ كتاب المطالبة لا يكون في المستقبل");
        }
    }
}
