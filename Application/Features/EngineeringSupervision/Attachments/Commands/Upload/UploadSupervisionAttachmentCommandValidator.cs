using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Attachments.Commands.Upload
{
    public class UploadSupervisionAttachmentCommandValidator : AbstractValidator<UploadSupervisionAttachmentCommand>
    {
        public UploadSupervisionAttachmentCommandValidator()
        {
            RuleFor(x => x.OwnerType).Must(v => SupervisionAttachmentRules.Owners.Contains((SupervisionEntityType)v)).WithMessage("صاحب المرفق غير مدعوم");
            RuleFor(x => x.OwnerId).GreaterThan(0).WithMessage("حدد صاحب المرفق");
            RuleFor(x => x.Kind).Must(v => Enum.IsDefined((SupervisionAttachmentKind)v)).WithMessage("اختر نوع المرفق");
            RuleFor(x => x.Caption).MaximumLength(SupervisionAttachmentRules.MaxCaptionLength).WithMessage($"الشرح بحد أقصى {SupervisionAttachmentRules.MaxCaptionLength} حرف");
        }
    }
}
