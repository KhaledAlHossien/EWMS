using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Indicators
{
    public class SupervisionIndicatorFilterValidator : AbstractValidator<SupervisionIndicatorFilterDto>
    {
        public SupervisionIndicatorFilterValidator()
        {
            RuleFor(x => x).Must(x => x.From.HasValue == x.To.HasValue).WithMessage("اكتب أول يوم في الفترة وآخر يوم معاً");
            When(x => x.From.HasValue && x.To.HasValue, () =>
            {
                RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).WithMessage("آخر يوم في الفترة قبل أولها");
                RuleFor(x => x).Must(x => new SupervisionPeriod(x.From!.Value, x.To!.Value).Days <= SupervisionPeriod.MaxDays).WithMessage(SupervisionPeriod.TooLong);
            });
            RuleFor(x => x.Path).Must(p => p is null || Enum.IsDefined((SupervisionTenderPath)p)).WithMessage("مسار التعاقد غير صحيح");
        }
    }
}
