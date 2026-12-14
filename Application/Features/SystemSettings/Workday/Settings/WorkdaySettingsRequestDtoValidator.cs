using Application.DTOs.Request.SystemSettings;
using FluentValidation;

namespace Application.Features.SystemSettings.Workday.Settings
{
    public class WorkdaySettingsRequestDtoValidator : AbstractValidator<WorkdaySettingsRequestDto>
    {
        public WorkdaySettingsRequestDtoValidator()
        {
            RuleFor(x => x.WorkEnd).GreaterThan(x => x.WorkStart).WithMessage("نهاية الدوام يجب أن تكون بعد بدايته");
            RuleFor(x => x.WorkDays).InclusiveBetween(1, WorkdayCalendar.AllDays).WithMessage("اختر يوم دوام واحداً على الأقل");

            RuleFor(x => x.RamadanEnd).NotNull().When(x => x.RamadanStart.HasValue).WithMessage("أدخل تاريخ نهاية رمضان مع تاريخ بدايته");
            RuleFor(x => x.RamadanStart).NotNull().When(x => x.RamadanEnd.HasValue).WithMessage("أدخل تاريخ بداية رمضان مع تاريخ نهايته");
            RuleFor(x => x.RamadanEnd).GreaterThanOrEqualTo(x => x.RamadanStart!.Value)
                .When(x => x.RamadanStart.HasValue && x.RamadanEnd.HasValue).WithMessage("نهاية رمضان يجب ألا تسبق بدايته");
            RuleFor(x => x.RamadanWorkEnd).NotNull().When(x => x.RamadanWorkStart.HasValue).WithMessage("أدخل نهاية دوام رمضان مع بدايته");
            RuleFor(x => x.RamadanWorkStart).NotNull().When(x => x.RamadanWorkEnd.HasValue).WithMessage("أدخل بداية دوام رمضان مع نهايته");
            RuleFor(x => x.RamadanWorkEnd).GreaterThan(x => x.RamadanWorkStart!.Value)
                .When(x => x.RamadanWorkStart.HasValue && x.RamadanWorkEnd.HasValue).WithMessage("نهاية دوام رمضان يجب أن تكون بعد بدايته");

            RuleFor(x => x.City)
                .Must(c => !string.IsNullOrWhiteSpace(c)).WithMessage("اسم المدينة مطلوب")
                .MaximumLength(100).WithMessage("اسم المدينة لا يتجاوز 100 حرف");
            RuleFor(x => x.Latitude).InclusiveBetween(-90, 90).WithMessage("خط العرض بين ‎-90 و 90");
            RuleFor(x => x.Longitude).InclusiveBetween(-180, 180).WithMessage("خط الطول بين ‎-180 و 180");
            RuleFor(x => x.UtcOffsetMinutes).InclusiveBetween(-720, 840).WithMessage("فرق التوقيت عن UTC بين ‎-720 و 840 دقيقة");
            RuleFor(x => x.CalcMethod).IsInEnum().WithMessage("طريقة الحساب: رابطة العالم الإسلامي أو جامعة أم القرى");
            RuleFor(x => x.AsrMethod).IsInEnum().WithMessage("طريقة حساب العصر غير معروفة");

            foreach (var (get, name) in new (Func<WorkdaySettingsRequestDto, int>, string)[]
            {
                (x => x.FajrAdjust, "الفجر"), (x => x.SunriseAdjust, "الشروق"), (x => x.DhuhrAdjust, "الظهر"),
                (x => x.AsrAdjust, "العصر"), (x => x.MaghribAdjust, "المغرب"), (x => x.IshaAdjust, "العشاء")
            })
                RuleFor(x => get(x)).InclusiveBetween(-30, 30).OverridePropertyName(name)
                    .WithMessage($"تعديل وقت {name} بين ‎-30 و +30 دقيقة");

            foreach (var (get, name) in new (Func<WorkdaySettingsRequestDto, int>, string)[]
            {
                (x => x.FajrIqamaMinutes, "الفجر"), (x => x.DhuhrIqamaMinutes, "الظهر"), (x => x.AsrIqamaMinutes, "العصر"),
                (x => x.MaghribIqamaMinutes, "المغرب"), (x => x.IshaIqamaMinutes, "العشاء")
            })
                RuleFor(x => get(x)).InclusiveBetween(0, 60).OverridePropertyName("إقامة " + name)
                    .WithMessage($"مدة إقامة {name} بين 0 و 60 دقيقة");

            RuleFor(x => x.PrayerReminderMinutes).InclusiveBetween(0, 60).WithMessage("التذكير قبل الأذان بين 0 و 60 دقيقة");
            RuleFor(x => x.HealthReminderEveryMinutes).InclusiveBetween(30, 480).WithMessage("فاصل التذكير الصحي بين 30 و 480 دقيقة");
        }
    }
}
