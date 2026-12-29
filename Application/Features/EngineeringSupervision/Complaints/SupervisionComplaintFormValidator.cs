using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Complaints
{
    public class SupervisionComplaintFormValidator : AbstractValidator<SupervisionComplaintFormDto>
    {
        public SupervisionComplaintFormValidator()
        {
            RuleFor(x => x.FiledAt).Must(v => v != default).WithMessage("تاريخ التظلم مطلوب").Must(v => v.Date <= DateTime.Today).WithMessage("تاريخ التظلم لا يكون في المستقبل");
            RuleFor(x => x.Text).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("نص التظلم مطلوب").MaximumLength(2000).WithMessage("نص التظلم بحد أقصى 2000 حرف");
        }
    }
}
