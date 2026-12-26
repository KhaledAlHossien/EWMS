using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using AutoMapper;
using MediatR;

namespace Application.Features.CentralStudies.Lookups.SubBeneficiaries.Commands.Update
{
    public class UpdateStudySubBeneficiaryCommandHandler : IRequestHandler<UpdateStudySubBeneficiaryCommand, StudySubBeneficiaryDto>
    {
        private readonly IStudyLookupService _service;
        private readonly IMapper _mapper;

        public UpdateStudySubBeneficiaryCommandHandler(IStudyLookupService service, IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        public async Task<StudySubBeneficiaryDto> Handle(UpdateStudySubBeneficiaryCommand request, CancellationToken ct)
        {
            var entity = await _service.GetSubBeneficiaryAsync(request.Id) ?? throw new KeyNotFoundException("الجهة الفرعية غير موجودة");
            var inUse = (await _service.SubBeneficiariesInUseAsync([entity.Id])).Count > 0;

            if (request.Dto.MainBeneficiaryId != entity.MainBeneficiaryId)
            {
                // الطلبات تحفظ الجهة الرئيسية والفرعية معاً، فنقلها يجعل الطلبات القديمة متناقضة
                if (inUse)
                    throw new InvalidOperationException("لا تُنقل جهة فرعية مختارة في طلبات دراسة أو مشاريع إشراف إلى جهة رئيسية أخرى — أضف جهة فرعية جديدة وعطّل هذه");
                entity.MainBeneficiary = await _service.GetBeneficiaryAsync(request.Dto.MainBeneficiaryId)
                    ?? throw new KeyNotFoundException("الجهة المستفيدة الرئيسية غير موجودة");
                entity.MainBeneficiaryId = entity.MainBeneficiary.Id;
            }

            var name = request.Dto.Name.Trim();
            if (await _service.SubBeneficiaryNameExistsAsync(entity.MainBeneficiaryId, name, entity.Id))
                throw new InvalidOperationException($"توجد جهة فرعية أخرى بهذا الاسم تحت «{entity.MainBeneficiary.Name}»");
            entity.Name = name;
            entity.IsActive = request.Dto.IsActive;
            await _service.SaveAsync();

            var dto = _mapper.Map<StudySubBeneficiaryDto>(entity);
            dto.InUse = inUse;
            return dto;
        }
    }
}
