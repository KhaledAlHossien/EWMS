using Application.DTOs.Request.CentralStudies;
using Application.Features.CentralStudies.Responses;
using FluentValidation;

namespace Application.Features.CentralStudies.StartOrders
{

    public class StudyStartOrderFormValidator : AbstractValidator<StudyStartOrderFormDto>
    {
        public StudyStartOrderFormValidator()
        {
            RuleFor(x => x.CompetentDepartmentId).GreaterThan(0).WithMessage("اختر القسم المختص");
            RuleFor(x => x.ProjectManagerUserId)
                .Must((d, _) => StudyRules.ManagerChoice(d.ProjectManagerUserId, d.ExternalManagerName) is not (null, null)).WithMessage(StudyRules.ManagerMissing)
                .Must((d, _) => StudyRules.ManagerChoice(d.ProjectManagerUserId, d.ExternalManagerName) is not ({ }, { })).WithMessage(StudyRules.ManagerBoth);
            RuleFor(x => x.ExternalManagerName).Must(v => v == null || v.Trim().Length <= StudyRules.ExternalManagerMaxLength)
                .WithMessage("اسم منسق المشروع الخارجي لا يتجاوز 200 حرف");
            RuleFor(x => x.OrderDate).NotEmpty().WithMessage("تاريخ الأمر مطلوب");
            RuleFor(x => x.StudyStartDate).NotEmpty().WithMessage("تاريخ بدء الدراسة مطلوب");
            RuleFor(x => x.StudyDeadline).NotEmpty().WithMessage("الحد الأقصى للإنهاء مطلوب")
                .GreaterThanOrEqualTo(x => x.StudyStartDate).WithMessage("الحد الأقصى للإنهاء لا يسبق تاريخ البدء");
            RuleFor(x => x.ProjectName).Must(v => v == null || v.Trim().Length <= 200).WithMessage("اسم المشروع لا يتجاوز 200 حرف");
            RuleFor(x => x.Staff).Must(s => s.Count <= 100).WithMessage("الكوادر 100 سطر على الأكثر")
                .Must(s => s.Select(x => x.DisciplineId).Distinct().Count() == s.Count).WithMessage("كل اختصاص مرة واحدة فقط");
            RuleForEach(x => x.Staff).ChildRules(s =>
            {
                s.RuleFor(x => x.DisciplineId).GreaterThan(0).WithMessage("اختر الاختصاص");
                s.RuleFor(x => x.StaffCount).InclusiveBetween(0, 1000).WithMessage("العدد بين 0 و1000");
            });
            RuleFor(x => x.Resources).Must(c => c.Count <= StudyResponseFormValidator.MaxItems).WithMessage("الموارد 200 على الأكثر");
            RuleForEach(x => x.Resources).SetValidator(new StudyItemFormValidator());
        }
    }
}
