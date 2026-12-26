using FluentValidation;

namespace Application.Features.CentralStudies.Requests.Commands.Create
{
    public class CreateStudyRequestCommandValidator : AbstractValidator<CreateStudyRequestCommand>
    {
        public CreateStudyRequestCommandValidator()
        {
            RuleFor(x => x.Dto).SetValidator(new StudyRequestFormValidator());
            // لا طلب جديد بلا رقم رسمي (طلب الواجهة 2026-12-20)؛ الطلبات الشفهية الموجودة يُسجَّل رقمها بـ OfficialNumber
            RuleFor(x => x.Dto.IsVerbal).Equal(false).WithName("isVerbal").WithMessage(StudyRequestSupport.VerbalClosed);
        }
    }
}
