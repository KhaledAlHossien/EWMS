using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.CentralStudiesBranch;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Projects
{
    /// <summary>هوية مشروع قائم بلا دراسة: تُدخل كلها. مشروع الدراسة تُنسخ هويته منها ولا يُفحص ما أُرسل</summary>
    public class SupervisionProjectIdentityValidator : AbstractValidator<SupervisionProjectFormDto>
    {
        public SupervisionProjectIdentityValidator()
        {
            RuleFor(x => x.Code).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("كود المشروع مطلوب")
                .MaximumLength(100).WithMessage("كود المشروع بحد أقصى 100 حرف");
            RuleFor(x => x.Name).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("اسم المشروع مطلوب")
                .MaximumLength(200).WithMessage("اسم المشروع بحد أقصى 200 حرف");
            RuleFor(x => x.OwnerName).Must((x, v) => x.OwnerBeneficiaryId is > 0 || !string.IsNullOrWhiteSpace(v))
                .WithMessage("اختر الجهة المالكة من القائمة أو اكتب اسمها")
                .MaximumLength(200).WithMessage("اسم الجهة المالكة بحد أقصى 200 حرف");
            RuleFor(x => x.SubBeneficiaryId).Must((x, v) => v is not > 0 || x.OwnerBeneficiaryId is > 0)
                .WithMessage("الجهة الفرعية تُختار بعد الجهة المالكة من القائمة");
            RuleFor(x => x.SubOwnerName).MaximumLength(200).WithMessage("اسم الجهة الفرعية بحد أقصى 200 حرف");
            RuleFor(x => x.GovernorateCode).Must(v => Governorates.IsValidCode(v?.Trim().ToUpperInvariant())).WithMessage("اختر المحافظة");
            RuleFor(x => x.Area).MaximumLength(200).WithMessage("المنطقة بحد أقصى 200 حرف");
            RuleFor(x => x.WorkType).Must(v => Enum.IsDefined((StudyWorkType)v)).WithMessage("اختر طبيعة المشروع");
        }
    }
}
