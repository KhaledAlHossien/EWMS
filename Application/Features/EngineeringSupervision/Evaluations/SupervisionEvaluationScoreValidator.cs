using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Evaluations
{
    public class SupervisionEvaluationScoreValidator : AbstractValidator<SupervisionEvaluationScoreFormDto>
    {
        public SupervisionEvaluationScoreValidator()
        {
            RuleFor(x => x.CriterionId).GreaterThan(0).WithMessage("حدّد بند البطاقة");
            RuleFor(x => x.Score).InclusiveBetween(1, SupervisionEvaluationRules.MaxScore).WithMessage($"العلامة من 1 إلى {SupervisionEvaluationRules.MaxScore}");
        }
    }
}
