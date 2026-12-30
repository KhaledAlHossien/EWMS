using FluentValidation;

namespace Application.Features.EngineeringSupervision.Settings.Commands.Update
{
    public class UpdateSupervisionSettingsCommandValidator : AbstractValidator<UpdateSupervisionSettingsCommand>
    {
        public UpdateSupervisionSettingsCommandValidator()
        {
            RuleFor(x => x.Dto.Terms).NotNull().WithMessage("أدخل النسب والمدد").SetValidator(new SupervisionTermsValidator());
            RuleFor(x => x.Dto.StaleProjectDays).InclusiveBetween(1, 365).WithMessage("مدة التنبيه على مشروع بلا تحديث بين 1 و365 يوماً");
            RuleFor(x => x.Dto.VisitEntryDays).InclusiveBetween(1, 60).WithMessage("مهلة إدخال نتائج الزيارة بين 1 و60 يوماً");
            RuleFor(x => x.Dto.ContractorStartDays).Must(v => v is null or >= 1 and <= 90).WithMessage("مهلة بدء المقاول بعد المباشرة بين 1 و90 يوماً");
            RuleFor(x => x.Dto.GuaranteeFirstAlertDays).InclusiveBetween(1, 365).WithMessage("التنبيه الأول لانتهاء الكفالة بين 1 و365 يوماً");
            RuleFor(x => x.Dto.GuaranteeSecondAlertDays).InclusiveBetween(0, 364).WithMessage("التنبيه الثاني لانتهاء الكفالة بين 0 و364 يوماً")
                .LessThan(x => x.Dto.GuaranteeFirstAlertDays).WithMessage("التنبيه الثاني أقرب إلى الانتهاء من الأول (أيام أقل)");
            RuleFor(x => x.Dto.Contracting!).SetValidator(new SupervisionContractingSettingsValidator()).When(x => x.Dto.Contracting != null);
        }
    }
}
