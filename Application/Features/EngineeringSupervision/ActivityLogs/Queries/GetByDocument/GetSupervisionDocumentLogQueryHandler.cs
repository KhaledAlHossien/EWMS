using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.ActivityLogs.Queries.GetByDocument
{
    /// <summary>
    /// سجل وثيقة لمن يحق له رؤيتها: منه تواقيع الجولات السابقة (تُمحى من الوثيقة عند إعادة إرسالها، وتبقى هنا). وهو وحده ما يعرض سجل
    /// قراري لجنتي الفض: لا مشروع لهما.
    /// </summary>
    public class GetSupervisionDocumentLogQueryHandler : IRequestHandler<GetSupervisionDocumentLogQuery, PagedResultDto<SupervisionActivityLogDto>>
    {
        private readonly ISupervisionActivityLogService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public GetSupervisionDocumentLogQueryHandler(ISupervisionActivityLogService service, SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionActivityLogDto>> Handle(GetSupervisionDocumentLogQuery request, CancellationToken ct)
        {
            var document = await _documents.LoadAsync(request.DocumentId, await _kit.ViewerAsync());
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Page, request.PageSize);
            var (items, total) = await _service.GetForDocumentAsync(document.Id, page, pageSize);
            return new PagedResultDto<SupervisionActivityLogDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
