using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Commands.Delete
{
    /// <summary>مسودة أو مرفوضة بلا مرفقات ولا يقوم عليها محضر؛ والمؤرشفة تُعاد إلى مسودة أولاً</summary>
    public class DeleteSupervisionDocumentCommandHandler : IRequestHandler<DeleteSupervisionDocumentCommand, Unit>
    {
        private readonly SupervisionDocumentSupport _support;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionDocumentCommandHandler(SupervisionDocumentSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionDocumentCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _support.LoadEditableAsync(request.Id, viewer);
            SupervisionGeneralDocumentSupport.EnsureGeneral(document);
            await _support.DeleteAsync(document);
            return Unit.Value;
        }
    }
}
