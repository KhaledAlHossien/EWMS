using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.Projects;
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
        private readonly SupervisionDocumentSupport _support;
        private readonly SupervisionGeneralDocumentSupport _general;
        private readonly SupervisionKit _kit;

        public CreateSupervisionDocumentCommandHandler(ISupervisionDocumentService service, SupervisionProjectSupport projects, SupervisionContractSupport contracts,
            SupervisionDocumentSupport support, SupervisionGeneralDocumentSupport general, SupervisionKit kit)
        {
            _service = service;
            _projects = projects;
            _contracts = contracts;
            _support = support;
            _general = general;
            _kit = kit;
        }

        public async Task<SupervisionDocumentDto> Handle(CreateSupervisionDocumentCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var dto = request.Dto;
            var kind = (SupervisionDocumentKind)dto.Kind;
            var project = await _projects.LoadAsync(dto.ProjectId, viewer);
            SupervisionRules.EnsureOpen(project);
            var document = SupervisionDocumentSupport.New(kind, project, await ContractAsync(dto, kind, project, viewer), viewer);
            await _general.ApplyAsync(dto, document);
            await _support.NumberAsync(document);
            await _service.AddAsync(document);
            await _support.LogAsync(document, SupervisionLogAction.Created, "أضاف");
            return await _support.HeaderAsync(document.Id, viewer);
        }

        /// <summary>عقد من المشروع نفسه: موقّع لأمر المباشرة وكتاب الانتهاء، وغير ملغى لغيرهما</summary>
        private async Task<SupervisionContract?> ContractAsync(SupervisionDocumentFormDto dto, SupervisionDocumentKind kind, SupervisionProject project, Viewer viewer)
        {
            if (dto.ContractId is not > 0) return null;
            var contract = SupervisionDocumentRules.NeedsContract(kind)
                ? await _support.SignedContractAsync(dto.ContractId.Value, viewer)
                : await _contracts.LoadAsync(dto.ContractId.Value, viewer);
            if (contract.ProjectId != project.Id) throw new InvalidOperationException("العقد المختار ليس من عقود هذا المشروع");
            if (contract.Status == SupervisionContractStatus.Cancelled) throw new InvalidOperationException("العقد المختار ملغى");
            return contract;
        }
    }
}
