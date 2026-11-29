using FluentValidation;

namespace Application.Features.CentralStudies.Requests
{
    /// <summary>
    /// رقم الطلب الرسمي من الديوان المركزي: إلزامي، حتى 30 حرفاً، أحرف وأرقام (StudyRules.IsLettersAndDigits)، وليس XXX المحجوز للطلب الشفهي.
    /// مصدر واحد لنموذج الطلب ولتسجيل الرقم الرسمي لطلب شفهي.
    /// </summary>
    public static class StudyRequestNumberRules
    {
        public const int MaxLength = 30;

        public static IRuleBuilderOptions<T, string> OfficialRequestNumber<T>(this IRuleBuilder<T, string> rule) =>
            rule.Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("رقم طلب الدراسة من الديوان المركزي مطلوب")
                .MaximumLength(MaxLength).WithMessage($"رقم طلب الدراسة لا يتجاوز {MaxLength} حرفاً")
                .Must(StudyRules.IsLettersAndDigits).WithMessage("رقم طلب الدراسة " + StudyRules.LettersAndDigitsHint)
                .Must(n => !StudyRules.IsVerbalPlaceholder(n))
                .WithMessage($"«{StudyRules.VerbalRequestNumber}» رقم الطلب الشفهي — حدّد «طلب شفهي» أو أدخل الرقم الرسمي من الديوان المركزي");
    }
}
