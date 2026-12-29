using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders
{
    /// <summary>للفشل والإلغاء</summary>
    public class SupervisionTenderCloseValidator : AbstractValidator<SupervisionTenderCloseDto>
    {
        public SupervisionTenderCloseValidator()
        {
            Include(new SupervisionReasonValidator());
            RuleFor(x => x.Cause).Must(c => c is null || Enum.IsDefined((SupervisionTenderClosingCause)c)).WithMessage("تصنيف السبب غير صحيح");
        }
    }
}
