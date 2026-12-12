using FluentValidation;

namespace Application.Features.CentralStudies.Projects.Commands.ReturnQualityAsBranchHead
{
    public class ReturnStudyProjectQualityAsBranchHeadCommandValidator : AbstractValidator<ReturnStudyProjectQualityAsBranchHeadCommand>
    {
        public ReturnStudyProjectQualityAsBranchHeadCommandValidator() =>
            RuleFor(x => x.Reason).NotEmpty().WithMessage("اذكر سبب إعادة المشروع إلى ضبط الجودة")
                .MaximumLength(1000).WithMessage("السبب لا يتجاوز 1000 حرف");
    }
}
