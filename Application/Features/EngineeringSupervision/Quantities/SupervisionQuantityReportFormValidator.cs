using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Quantities
{
    public class SupervisionQuantityReportFormValidator : AbstractValidator<SupervisionQuantityReportFormDto>
    {
        public SupervisionQuantityReportFormValidator()
        {
            Include(new SupervisionPaperHeaderValidator());
            RuleFor(x => x.Members).MustBeValidItems(new SupervisionCommitteeMemberValidator(), "العضو", "الأعضاء", SupervisionDocumentRules.MaxMembers);
            RuleFor(x => x.StageNumber).Must(v => v is null or (> 0 and < 1000)).WithMessage("رقم التقرير المرحلي بين 1 و999");
            RuleFor(x => x.PeriodFrom).Must(v => v != default).WithMessage("بداية فترة الحصر مطلوبة");
            RuleFor(x => x.PeriodTo).Cascade(CascadeMode.Stop)
                .Must(v => v != default).WithMessage("نهاية فترة الحصر مطلوبة")
                .Must((x, v) => v.Date >= x.PeriodFrom.Date).WithMessage("نهاية فترة الحصر قبل بدايتها")
                .Must(v => v.Date <= DateTime.Today).WithMessage("نهاية فترة الحصر لا تكون في المستقبل");
            RuleFor(x => x.ProgressPercent).Must(v => v is null or (>= 0 and <= 100)).WithMessage("نسبة الإنجاز بين 0 و100");
            RuleFor(x => x.Lines).MustBeValidItems(new SupervisionQuantityLineValidator());
        }
    }
}
