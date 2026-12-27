using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Commands.Create
{
    /// <summary>
    /// تُسجَّل الزيارة قبل الخروج فتأخذ رقمها وتُطبع ورقتها ويُشعَر من يخرج إليها (النظام داخلي، والنتائج تُدخل بعد العودة).
    /// وزيارة تمت أو وردت ورقتها من الفرع التنفيذي تُسجَّل بموعدها الماضي.
    /// </summary>
    public class CreateSupervisionVisitCommandHandler : IRequestHandler<CreateSupervisionVisitCommand, SupervisionVisitDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionVisitSupport _support;
        private readonly SupervisionVisitNotices _notices;
        private readonly SupervisionKit _kit;

        public CreateSupervisionVisitCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionVisitSupport support,
            SupervisionVisitNotices notices, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _notices = notices;
            _kit = kit;
        }

        public async Task<SupervisionVisitDto> Handle(CreateSupervisionVisitCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _documents.ContractForAsync(SupervisionDocumentKind.FieldVisit, request.Dto.ContractId, viewer);
            var document = SupervisionDocumentSupport.New(SupervisionDocumentKind.FieldVisit, contract.Project, contract, viewer);
            document.Visit = new SupervisionVisit();
            await _support.ApplyPlanAsync(request.Dto, document);
            await _documents.NumberAsync(document);
            await _service.AddAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Created, "سجّل", $"الموعد: {document.Visit.PlannedAt:yyyy/MM/dd HH:mm}");
            await _notices.AssignedAsync(document, SupervisionVisitNotices.StaffOf(document), viewer, document.CreatedAt);
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}
