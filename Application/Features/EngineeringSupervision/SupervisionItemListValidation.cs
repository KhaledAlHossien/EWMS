using FluentValidation;
using FluentValidation.Results;

namespace Application.Features.EngineeringSupervision
{
    /// <summary>فحص قائمة بنود (جدول كميات أو عقد): العدد، ثم كل بند برسالة تذكر ترتيبه («البند 7: الوحدة مطلوبة»)</summary>
    public static class SupervisionItemListValidation
    {
        public static void MustBeValidItems<T, TItem>(this IRuleBuilder<T, List<TItem>> rule, IValidator<TItem> validator) =>
            rule.Custom((items, context) =>
            {
                if (items == null) return;
                if (items.Count > SupervisionItemRules.MaxItems)
                {
                    context.AddFailure($"البنود {SupervisionItemRules.MaxItems} على الأكثر");
                    return;
                }
                for (var i = 0; i < items.Count; i++)
                    foreach (var failure in validator.Validate(items[i]).Errors)
                        context.AddFailure(new ValidationFailure($"{context.PropertyPath}[{i}].{failure.PropertyName}", $"البند {i + 1}: {failure.ErrorMessage}"));
            });
    }
}
