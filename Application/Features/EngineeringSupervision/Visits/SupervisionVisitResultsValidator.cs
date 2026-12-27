using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Visits
{
    /// <summary>
    /// المواعيد التي يعمل بها النظام (الزيارة التالية ومعالجة الملاحظات) لا تكون قبل الزيارة نفسها؛ وما كُتب على الورق خطأً
    /// يبقى في صورتها.
    /// </summary>
    public class SupervisionVisitResultsValidator : AbstractValidator<SupervisionVisitResultsDto>
    {
        public SupervisionVisitResultsValidator()
        {
            RuleFor(x => x.VisitedAt).Must(v => v != default).WithMessage("تاريخ الزيارة ووقتها مطلوبان")
                .Must(v => SupervisionRules.Local(v).Date <= DateTime.Today).WithMessage("تاريخ الزيارة لا يكون في المستقبل");
            RuleFor(x => x.ContractorRepresentative).MaximumLength(150).WithMessage("ممثل الجهة المنفذة بحد أقصى 150 حرفاً");
            RuleFor(x => x.SiteEngineer).MaximumLength(150).WithMessage("مهندس الموقع بحد أقصى 150 حرفاً");
            RuleFor(x => x.WorksInProgress).MaximumLength(4000).WithMessage("الأعمال الجارية بحد أقصى 4000 حرف");
            RuleFor(x => x.WorkProgressPercent).Must(v => v is null or (>= 0 and <= 100)).WithMessage("نسبة الإنجاز بين 0 و100");
            RuleFor(x => x.Recommendations).MaximumLength(4000).WithMessage("التوصيات بحد أقصى 4000 حرف");
            RuleFor(x => x.ReferredTo).MaximumLength(200).WithMessage("جهة الإحالة بحد أقصى 200 حرف");
            RuleFor(x => x.NextVisitDate).Must((x, v) => v == null || v.Value.Date >= Day(x)).WithMessage("موعد الزيارة التالية قبل تاريخ هذه الزيارة — صحّحه")
                .Must((x, v) => v == null || v <= DateTime.Today.AddYears(1)).WithMessage("موعد الزيارة التالية بعد أكثر من سنة — راجعه");
            RuleFor(x => x.People).MustBeValidPeople();
            RuleFor(x => x.Findings).MustBeValidItems(new SupervisionVisitFindingValidator(), "الملاحظة", "الملاحظات", SupervisionVisitRules.MaxFindings);
            RuleFor(x => x.Findings).Must((x, items) => items == null || items.All(f => f?.DueDate == null || f.DueDate.Value.Date >= Day(x)))
                .WithMessage("موعد معالجة ملاحظة قبل تاريخ الزيارة — صحّحه أو اتركه فارغاً");
            RuleFor(x => x.Checks).MustBeValidItems(new SupervisionVisitCheckValidator(), "الفحص", "الفحوص", SupervisionVisitRules.MaxChecks);
            RuleFor(x => x.FollowUps).MustBeValidItems(new SupervisionVisitFollowUpValidator(), "المتابعة", "المتابعات", SupervisionVisitRules.MaxFollowUps);
            RuleFor(x => x.FollowUps).Must((x, items) => items == null || items.All(f => f?.DueDate == null || f.DueDate.Value.Date >= Day(x)))
                .WithMessage("موعد معالجة جديد قبل تاريخ الزيارة — صحّحه أو اتركه فارغاً");
        }

        private static DateTime Day(SupervisionVisitResultsDto dto) => SupervisionRules.Local(dto.VisitedAt).Date;
    }
}
