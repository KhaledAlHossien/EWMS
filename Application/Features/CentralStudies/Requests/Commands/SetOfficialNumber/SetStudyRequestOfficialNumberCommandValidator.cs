using FluentValidation;

namespace Application.Features.CentralStudies.Requests.Commands.SetOfficialNumber
{
    public class SetStudyRequestOfficialNumberCommandValidator : AbstractValidator<SetStudyRequestOfficialNumberCommand>
    {
        public SetStudyRequestOfficialNumberCommandValidator() =>
            RuleFor(x => x.Dto.RequestNumber).OfficialRequestNumber();
    }
}
