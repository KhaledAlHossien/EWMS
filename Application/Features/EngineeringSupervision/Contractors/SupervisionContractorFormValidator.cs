using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contractors
{
    public class SupervisionContractorFormValidator : AbstractValidator<SupervisionContractorFormDto>
    {
        public SupervisionContractorFormValidator()
        {
            RuleFor(x => x.Kind).Must(v => Enum.IsDefined((SupervisionContractorKind)v)).WithMessage("اختر النوع: مقاول أو استشاري أو مزوّد");
            RuleFor(x => x.Name).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("الاسم مطلوب")
                .MaximumLength(200).WithMessage("الاسم بحد أقصى 200 حرف");
            RuleFor(x => x.CompanyName).MaximumLength(200).WithMessage("اسم الشركة بحد أقصى 200 حرف");
            RuleFor(x => x.NationalId).MaximumLength(20).WithMessage("الرقم الوطني بحد أقصى 20 خانة")
                .Must(v => string.IsNullOrWhiteSpace(v) || v.Trim().All(char.IsAsciiLetterOrDigit)).WithMessage("الرقم الوطني أرقام وحروف لاتينية بلا فراغات");
            RuleFor(x => x.Phone).Must(PhoneRules.IsValid).WithMessage("رقم الهاتف غير صالح: موبايل ‎09xxxxxxxx أو هاتف أرضي مع رمز المحافظة");
            RuleFor(x => x.Address).MaximumLength(300).WithMessage("العنوان بحد أقصى 300 حرف");
            RuleFor(x => x.Specialty).MaximumLength(200).WithMessage("الاختصاص بحد أقصى 200 حرف");
            RuleFor(x => x.CommercialRegister).MaximumLength(50).WithMessage("رقم السجل التجاري بحد أقصى 50 حرفاً");
            RuleFor(x => x.UnionMembership).MaximumLength(50).WithMessage("رقم عضوية النقابة بحد أقصى 50 حرفاً");
            RuleFor(x => x.FinancialCapacityUsd).GreaterThanOrEqualTo(0).When(x => x.FinancialCapacityUsd != null).WithMessage("الملاءة المالية لا تكون سالبة")
                .PrecisionScale(18, 2, true).WithMessage("الملاءة المالية بمنزلتين عشريتين على الأكثر");
            RuleFor(x => x.Notes).MaximumLength(1000).WithMessage("الملاحظات بحد أقصى 1000 حرف");
        }
    }
}
