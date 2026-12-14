using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using AutoMapper;
using Domain.Entities.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Lookups.SubBeneficiaries.Commands.Create
{
    public class CreateStudySubBeneficiaryCommandHandler : IRequestHandler<CreateStudySubBeneficiaryCommand, StudySubBeneficiaryDto>
    {
        private readonly IStudyLookupService _service;
        private readonly IMapper _mapper;

        public CreateStudySubBeneficiaryCommandHandler(IStudyLookupService service, IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        public async Task<StudySubBeneficiaryDto> Handle(CreateStudySubBeneficiaryCommand request, CancellationToken ct)
        {
            var main = await _service.GetBeneficiaryAsync(request.Dto.MainBeneficiaryId)
                ?? throw new KeyNotFoundException("الجهة المستفيدة الرئيسية غير موجودة");
            var name = request.Dto.Name.Trim();
            if (await _service.SubBeneficiaryNameExistsAsync(main.Id, name))
                throw new InvalidOperationException($"توجد جهة فرعية بهذا الاسم تحت «{main.Name}»");

            var entity = new StudySubBeneficiary { MainBeneficiaryId = main.Id, Name = name, IsActive = request.Dto.IsActive };
            await _service.AddAsync(entity);
            entity.MainBeneficiary = main;
            return _mapper.Map<StudySubBeneficiaryDto>(entity);
        }
    }
}
