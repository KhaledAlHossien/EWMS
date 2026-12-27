using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.PriceMatches.Commands.Update
{
    /// <summary>مسودة (أو مرفوضة تعود مسودة)؛ وعقدها لا يتغير</summary>
    public class UpdateSupervisionPriceMatchCommandHandler : IRequestHandler<UpdateSupervisionPriceMatchCommand, SupervisionPriceMatchDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionPriceMatchService _matches;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionPriceMatchSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionPriceMatchCommandHandler(ISupervisionDocumentService service, ISupervisionPriceMatchService matches, SupervisionDocumentSupport documents,
            SupervisionPriceMatchSupport support, SupervisionKit kit)
        {
            _service = service;
            _matches = matches;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionPriceMatchDto> Handle(UpdateSupervisionPriceMatchCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentKind.PriceMatch);
            var before = await _support.DetailAsync(document.Id, viewer);
            await _matches.GetWithLinesAsync(document.Id);
            await _support.ApplyAsync(request.Dto, document);
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);

            var after = await _support.DetailAsync(document.Id, viewer);
            var changes = SupervisionPriceMatchChanges.Between(before, after);
            if (changes.Any) await _documents.LogAsync(document, SupervisionLogAction.Edited, "عدّل", changes.Text);
            return after;
        }
    }
}
