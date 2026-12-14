using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using AutoMapper;
using MediatR;

namespace Application.Features.CentralStudies.Lookups.SubBeneficiaries.Queries.GetAll
{
    public class GetStudySubBeneficiariesQueryHandler : IRequestHandler<GetStudySubBeneficiariesQuery, List<StudySubBeneficiaryDto>>
    {
        private readonly IStudyLookupService _service;
        private readonly IMapper _mapper;

        public GetStudySubBeneficiariesQueryHandler(IStudyLookupService service, IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        public async Task<List<StudySubBeneficiaryDto>> Handle(GetStudySubBeneficiariesQuery request, CancellationToken ct)
        {
            var items = await _service.GetSubBeneficiariesAsync(request.MainBeneficiaryId, request.ActiveOnly);
            var used = await _service.SubBeneficiariesInUseAsync(items.Select(x => x.Id));
            return items.Select(x =>
            {
                var dto = _mapper.Map<StudySubBeneficiaryDto>(x);
                dto.InUse = used.Contains(x.Id);
                return dto;
            }).ToList();
        }
    }
}
