using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Queries.GetById
{
    /// <summary>رأس وثيقة من أي نوع يراه؛ وتفاصيل الزيارة والحصر والمواد من صفحاتها</summary>
    public class GetSupervisionDocumentByIdQueryHandler : IRequestHandler<GetSupervisionDocumentByIdQuery, SupervisionDocumentDto>
    {
        private readonly SupervisionDocumentSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionDocumentByIdQueryHandler(SupervisionDocumentSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionDocumentDto> Handle(GetSupervisionDocumentByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _support.LoadAsync(request.Id, viewer);
            return await _support.HeaderAsync(document.Id, viewer);
        }
    }
}
