using FluentValidation;
using FluentValidation.Results;

namespace Application.Features.EngineeringSupervision
{
    /// <summary>فحص قائمة في نموذج (بنود، ملاحظات زيارة، أسماء): العدد، ثم كل عنصر برسالة تذكر ترتيبه («البند 7: الوحدة مطلوبة»)</summary>
    public static class SupervisionItemListValidation
    {
        /// <param name="label">اسم العنصر في الرسالة</param>
        /// <param name="plural">اسم القائمة في رسالة تجاوز العدد</param>
        public static void MustBeValidItems<T, TItem>(this IRuleBuilder<T, List<TItem>?> rule, IValidator<TItem> validator,
            string label = "البند", string plural = "البنود", int max = SupervisionItemRules.MaxItems) =>
            rule.Custom((items, context) =>
            {
                if (items == null) return;
                if (items.Count > max)
                {
                    context.AddFailure($"{plural} {max} على الأكثر");
                    return;
                }
                for (var i = 0; i < items.Count; i++)
                {
                    if (items[i] == null)
                    {
                        context.AddFailure(new ValidationFailure($"{context.PropertyPath}[{i}]", $"{label} {i + 1}: فارغ"));
                        continue;
                    }
                    foreach (var failure in validator.Validate(items[i]).Errors)
                        context.AddFailure(new ValidationFailure($"{context.PropertyPath}[{i}].{failure.PropertyName}", $"{label} {i + 1}: {failure.ErrorMessage}"));
                }
            });
    }
}
