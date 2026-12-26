using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Guarantees
{
    public class SupervisionGuaranteeFormValidator : AbstractValidator<SupervisionGuaranteeFormDto>
    {
        public SupervisionGuaranteeFormValidator()
        {
            RuleFor(x => x.Kind).Must(v => Enum.IsDefined((SupervisionGuaranteeKind)v)).WithMessage("اختر نوع التأمين: أولي أو نهائي");
            RuleFor(x => x.Form).Must(v => Enum.IsDefined((SupervisionGuaranteeForm)v)).WithMessage("اختر شكل التأمين: كفالة مصرفية أو شيك مصدق أو نقدي أو إعفاء");
            RuleFor(x => x.Number).MaximumLength(50).WithMessage("رقم الكفالة أو الإيصال بحد أقصى 50 حرفاً");
            RuleFor(x => x.BankName).Must(v => !string.IsNullOrWhiteSpace(v)).When(x => IsBankForm(x.Form)).WithMessage("اسم المصرف مطلوب للكفالة المصرفية والشيك المصدق");
            RuleFor(x => x.BankName).MaximumLength(150).WithMessage("اسم المصرف بحد أقصى 150 حرفاً");
            RuleFor(x => x.Amount).Equal(0).When(x => IsExemption(x.Form)).WithMessage("الإعفاء بلا مبلغ — اجعل المبلغ صفراً");
            RuleFor(x => x.Amount).Must(v => v is > 0 and <= SupervisionItemRules.MaxAmount).When(x => !IsExemption(x.Form)).WithMessage("مبلغ التأمين رقم موجب");
            RuleFor(x => x.Amount).PrecisionScale(18, 2, true).WithMessage("المبلغ بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.Currency).Must(v => Enum.IsDefined((SupervisionCurrency)v)).WithMessage("اختر عملة التأمين: دولار أو ليرة سورية");
            RuleFor(x => x.IssueDate).Must(v => v != default).WithMessage("تاريخ إصدار التأمين مطلوب")
                .Must(v => v.Date <= DateTime.Today).WithMessage("تاريخ إصدار التأمين لا يكون في المستقبل");
            RuleFor(x => x.ExpiryDate).Must((x, v) => v == null || v.Value.Date >= x.IssueDate.Date).WithMessage("تاريخ انتهاء التأمين لا يسبق تاريخ إصداره");
        }

        private static bool IsBankForm(int form) =>
            (SupervisionGuaranteeForm)form is SupervisionGuaranteeForm.BankGuarantee or SupervisionGuaranteeForm.CertifiedCheque;

        private static bool IsExemption(int form) => (SupervisionGuaranteeForm)form == SupervisionGuaranteeForm.Exemption;
    }
}
