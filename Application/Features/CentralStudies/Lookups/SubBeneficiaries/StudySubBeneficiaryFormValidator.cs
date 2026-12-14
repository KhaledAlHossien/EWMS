using Application.DTOs.Request.CentralStudies;
using FluentValidation;

namespace Application.Features.CentralStudies.Lookups.SubBeneficiaries
{
    public class StudySubBeneficiaryFormValidator : AbstractValidator<StudySubBeneficiaryFormDto>
    {
        public StudySubBeneficiaryFormValidator()
        {
            RuleFor(x => x.MainBeneficiaryId).GreaterThan(0).WithMessage("اختر الجهة المستفيدة الرئيسية");
            RuleFor(x => x.Name).NotEmpty().WithMessage("اسم الجهة الفرعية مطلوب")
                .MaximumLength(200).WithMessage("اسم الجهة الفرعية لا يتجاوز 200 حرف");
        }
    }
}
