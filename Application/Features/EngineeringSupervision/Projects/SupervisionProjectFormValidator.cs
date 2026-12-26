using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Projects
{
    /// <summary>ما يُدخل في كل مشروع، من دراسة أو بلا دراسة. هوية مشروع بلا دراسة في SupervisionProjectIdentityValidator</summary>
    public class SupervisionProjectFormValidator : AbstractValidator<SupervisionProjectFormDto>
    {
        public SupervisionProjectFormValidator()
        {
            RuleFor(x => x.ExecutingBranchId).GreaterThan(0).WithMessage("اختر الفرع التنفيذي");
            RuleFor(x => x.ExecutionOrderNumber).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("رقم أمر التنفيذ مطلوب — لا يُفتح المشروع قبل وصوله")
                .MaximumLength(50).WithMessage("رقم أمر التنفيذ بحد أقصى 50 حرفاً");
            RuleFor(x => x.ExecutionOrderDate).Must(v => v != default).WithMessage("تاريخ أمر التنفيذ مطلوب — لا يُفتح المشروع قبل وصوله")
                .Must(v => v.Date <= DateTime.Today).WithMessage("تاريخ أمر التنفيذ لا يكون في المستقبل");
            RuleFor(x => x.OwnerContractNumber).MaximumLength(50).WithMessage("رقم العقد مع الجهة المالكة بحد أقصى 50 حرفاً");
            RuleFor(x => x.Notes).MaximumLength(2000).WithMessage("الملاحظات بحد أقصى 2000 حرف");
        }
    }
}
