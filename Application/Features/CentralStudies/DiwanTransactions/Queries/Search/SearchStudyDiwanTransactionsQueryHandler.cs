using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using Application.Interfaces.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.DiwanTransactions.Queries.Search
{
    public class SearchStudyDiwanTransactionsQueryHandler : IRequestHandler<SearchStudyDiwanTransactionsQuery, PagedResultDto<StudyDiwanTransactionDto>>
    {
        private readonly IStudyDiwanTransactionService _service;
        private readonly StudyKit _kit;
        private readonly StudyDiwanTransactionSupport _support;

        public SearchStudyDiwanTransactionsQueryHandler(IStudyDiwanTransactionService service, StudyKit kit, StudyDiwanTransactionSupport support)
        {
            _service = service;
            _kit = kit;
            _support = support;
        }

        public async Task<PagedResultDto<StudyDiwanTransactionDto>> Handle(SearchStudyDiwanTransactionsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, size) = StudyRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (items, total) = await _service.SearchAsync(request.Filter, StudyRules.BranchLimit(viewer), page, size);
            var dtos = new List<StudyDiwanTransactionDto>(items.Count);
            foreach (var x in items) dtos.Add(await _support.ToDtoAsync(x, viewer));   // تتابعاً: سياق EF واحد
            return new PagedResultDto<StudyDiwanTransactionDto>
            {
                Items = dtos,
                TotalCount = total,
                Page = page,
                PageSize = size
            };
        }
    }
}
