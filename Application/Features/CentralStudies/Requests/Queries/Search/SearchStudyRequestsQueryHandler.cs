using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using Application.Interfaces.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Requests.Queries.Search
{
    public class SearchStudyRequestsQueryHandler : IRequestHandler<SearchStudyRequestsQuery, PagedResultDto<StudyRequestDto>>
    {
        private readonly IStudyRequestService _service;
        private readonly StudyKit _kit;
        private readonly StudyRequestSupport _support;

        public SearchStudyRequestsQueryHandler(IStudyRequestService service, StudyKit kit, StudyRequestSupport support)
        {
            _service = service;
            _kit = kit;
            _support = support;
        }

        public async Task<PagedResultDto<StudyRequestDto>> Handle(SearchStudyRequestsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, size) = StudyRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (items, total) = await _service.SearchAsync(request.Filter, StudyRules.BranchLimit(viewer), page, size);
            var dtos = new List<StudyRequestDto>(items.Count);
            foreach (var x in items) dtos.Add(await _support.ToDtoAsync(x, viewer));   // تتابعاً: سياق EF واحد
            return new PagedResultDto<StudyRequestDto>
            {
                Items = dtos,
                TotalCount = total,
                Page = page,
                PageSize = size
            };
        }
    }
}
