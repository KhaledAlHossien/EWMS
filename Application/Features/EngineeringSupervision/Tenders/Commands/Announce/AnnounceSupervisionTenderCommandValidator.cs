using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Announce
{
    public class AnnounceSupervisionTenderCommandValidator : AbstractValidator<AnnounceSupervisionTenderCommand>
    {
        public AnnounceSupervisionTenderCommandValidator()
        {
            RuleFor(x => x.Dto.AnnouncementNumber).MaximumLength(50).WithMessage("رقم الإعلان بحد أقصى 50 حرفاً");
            RuleFor(x => x.Dto.OpensAt).Must(v => v != default).WithMessage("بداية التقديم مطلوبة بالتاريخ والساعة");
            RuleFor(x => x.Dto.ClosesAt).Must(v => v != default).WithMessage("نهاية التقديم مطلوبة بالتاريخ والساعة");
            RuleFor(x => x.Dto.ReceivingPlace).MaximumLength(300).WithMessage("مكان التقديم بحد أقصى 300 حرف");
            RuleFor(x => x.Dto.InquiryContact).MaximumLength(200).WithMessage("جهة الاستفسار بحد أقصى 200 حرف");
            RuleFor(x => x.Dto.ShortPeriodReason).MaximumLength(500).WithMessage("القرار المعلل بحد أقصى 500 حرف");
        }
    }
}
