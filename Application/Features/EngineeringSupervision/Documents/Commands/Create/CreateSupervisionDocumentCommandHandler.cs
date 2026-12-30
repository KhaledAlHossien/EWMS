using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.Projects;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Commands.Create
{
    /// <summary>مسودة وثيقة عامة: تُعدَّل وتُرفع صورتها الموقّعة، ثم تُؤرشف فيثبت أثرها</summary>
    public class CreateSupervisionDocumentCommandHandler : IRequestHandler<CreateSupervisionDocumentCommand, SupervisionDocumentDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionProjectSupport _projects;
        private readonly SupervisionContractSupport _contracts;
        private readonly SupervisionTenderSupport _tenders;
        private readonly ISupervisionTenderAwardService _awards;
        private readonly SupervisionDocumentSupport _support;
        private readonly SupervisionGeneralDocumentSupport _general;
        private readonly SupervisionKit _kit;

        public CreateSupervisionDocumentCommandHandler(ISupervisionDocumentService service, SupervisionProjectSupport projects, SupervisionContractSupport contracts,
            SupervisionTenderSupport tenders, ISupervisionTenderAwardService awards, SupervisionDocumentSupport support, SupervisionGeneralDocumentSupport general, SupervisionKit kit)
        {
            _service = service;
            _projects = projects;
            _contracts = contracts;
            _tenders = tenders;
            _awards = awards;
            _support = support;
            _general = general;
            _kit = kit;
        }

        public async Task<SupervisionDocumentDto> Handle(CreateSupervisionDocumentCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await NewAsync(request.Dto, (SupervisionDocumentKind)request.Dto.Kind, viewer);
            await _general.ApplyAsync(request.Dto, document);
            await _support.NumberAsync(document);
            await _service.AddAsync(document);
            await _support.LogAsync(document, SupervisionLogAction.Created, "أضاف");
            return await _support.HeaderAsync(document.Id, viewer);
        }

        /// <summary>قرار لجنة فض لفرع المستخدم، أو إخطار ترسية لعمليته، أو وثيقة لمشروعها</summary>
        private async Task<SupervisionDocument> NewAsync(SupervisionDocumentFormDto dto, SupervisionDocumentKind kind, Viewer viewer)
        {
            if (SupervisionDocumentRules.IsOpeningCommittee(kind))
            {
                var branchId = SupervisionRules.BranchForNew(viewer, dto.BranchId);
                if (dto.BranchId is int chosen) SupervisionRules.EnsureInScope(viewer, chosen);
                return SupervisionDocumentSupport.New(kind, branchId, viewer);
            }
            if (kind == SupervisionDocumentKind.AwardNotice)
            {
                var notice = SupervisionDocumentSupport.New(kind, await _tenders.TenderForAsync(kind, dto.TenderId!.Value, viewer), viewer);
                notice.AwardDocumentId = (await _awards.GetCurrentAsync(dto.TenderId.Value))?.DocumentId;
                return notice;
            }
            var project = await _projects.LoadAsync(dto.ProjectId, viewer);
            SupervisionRules.EnsureOpen(project);
            return SupervisionDocumentSupport.New(kind, project, await ContractAsync(dto, kind, project, viewer), viewer);
        }

        /// <summary>عقد من المشروع نفسه، ومرحلته تسمح بهذا النوع</summary>
        private async Task<SupervisionContract?> ContractAsync(SupervisionDocumentFormDto dto, SupervisionDocumentKind kind, SupervisionProject project, Viewer viewer)
        {
            if (dto.ContractId is not > 0) return null;
            var contract = await _contracts.LoadAsync(dto.ContractId.Value, viewer);
            if (contract.ProjectId != project.Id) throw new InvalidOperationException("العقد المختار ليس من عقود هذا المشروع");
            SupervisionDocumentSupport.EnsureFits(kind, contract);
            return contract;
        }
    }
}
