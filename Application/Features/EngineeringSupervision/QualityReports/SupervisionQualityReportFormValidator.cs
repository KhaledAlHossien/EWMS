using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Visits;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.QualityReports
{
    public class SupervisionQualityReportFormValidator : AbstractValidator<SupervisionQualityReportFormDto>
    {
        public SupervisionQualityReportFormValidator()
        {
            Include(new SupervisionDocumentHeaderValidator());
            RuleFor(x => x.VisitedAt).Must(v => v != default).WithMessage("تاريخ الزيارة الميدانية للجنة مطلوب")
                .Must(v => SupervisionRules.Local(v).Date <= DateTime.Today).WithMessage("تاريخ الزيارة الميدانية لا يكون في المستقبل");
            RuleFor(x => x.CheckedReferences).Must(SupervisionQualityReportRules.AreReferences).WithMessage("مرجع غير معروف في قائمة المراجع التي جرى التحقق منها");
            RuleFor(x => x.Recommendations).MaximumLength(4000).WithMessage("التوصيات بحد أقصى 4000 حرف");
            RuleFor(x => x.Members).MustBeValidItems(new SupervisionCommitteeMemberValidator(), "العضو", "أعضاء اللجنة", SupervisionDocumentRules.MaxMembers);
            RuleFor(x => x.Findings).MustBeValidItems(new SupervisionVisitFindingValidator(), "الملاحظة", "الملاحظات", SupervisionVisitRules.MaxFindings);
            RuleFor(x => x.Findings).Must((x, items) => SupervisionVisitRules.DueAfter(items?.Select(f => f?.DueDate), x.VisitedAt))
                .WithMessage("تاريخ استحقاق معالجة ملاحظة قبل زيارة اللجنة — صحّحه أو اتركه فارغاً");
            RuleFor(x => x.Checks).MustBeValidItems(new SupervisionVisitCheckValidator(quality: true), "الفحص", "الفحوص", SupervisionVisitRules.MaxChecks);
            RuleFor(x => x.FollowUps).MustBeValidItems(new SupervisionVisitFollowUpValidator(), "المتابعة", "المتابعات", SupervisionVisitRules.MaxFollowUps);
            RuleFor(x => x.FollowUps).Must((x, items) => SupervisionVisitRules.DueAfter(items?.Select(f => f?.DueDate), x.VisitedAt))
                .WithMessage("موعد معالجة جديد قبل زيارة اللجنة — صحّحه أو اتركه فارغاً");
        }
    }
}
