using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Attachments.Commands.Update
{
    public class UpdateSupervisionAttachmentCommandValidator : AbstractValidator<UpdateSupervisionAttachmentCommand>
    {
        public UpdateSupervisionAttachmentCommandValidator()
        {
            RuleFor(x => x.Dto.Kind).Must(v => Enum.IsDefined((SupervisionAttachmentKind)v)).WithMessage("اختر نوع المرفق");
            RuleFor(x => x.Dto.Caption).MaximumLength(SupervisionAttachmentRules.MaxCaptionLength).WithMessage($"الشرح بحد أقصى {SupervisionAttachmentRules.MaxCaptionLength} حرف");
        }
    }
}
