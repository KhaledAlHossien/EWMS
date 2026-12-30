using Application.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Penalties;
using Application.Features.EngineeringSupervision.PriceMatches;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Acceptances.Queries.GetProgress
{
    public class GetSupervisionAcceptanceProgressQueryHandler : IRequestHandler<GetSupervisionAcceptanceProgressQuery, SupervisionAcceptanceProgressDto>
    {
        private readonly ISupervisionAcceptanceService _service;
        private readonly ISupervisionDocumentService _documents;
        private readonly ISupervisionContractService _contractService;
        private readonly SupervisionContractSupport _contracts;
        private readonly SupervisionKit _kit;

        public GetSupervisionAcceptanceProgressQueryHandler(ISupervisionAcceptanceService service, ISupervisionDocumentService documents,
            ISupervisionContractService contractService, SupervisionContractSupport contracts, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _contractService = contractService;
            _contracts = contracts;
            _kit = kit;
        }

        public async Task<SupervisionAcceptanceProgressDto> Handle(GetSupervisionAcceptanceProgressQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _contracts.LoadAsync(request.ContractId, viewer);
            var rows = (await _service.GetProgressAsync(contract.Id, SupervisionAcceptanceRules.Steps)).ToLookup(r => r.Kind);
            List<SupervisionAcceptanceStepDto> steps = [];
            foreach (var kind in SupervisionAcceptanceRules.Steps) steps.Add(await StepAsync(kind, rows, contract, viewer));
            return new SupervisionAcceptanceProgressDto
            {
                Contract = new SupervisionDocumentContractDto
                {
                    Id = contract.Id,
                    Number = contract.Number,
                    Title = contract.Title,
                    ContractorName = contract.Contractor.Name,
                    Status = (int)contract.Status,
                    StatusName = SupervisionRules.Name(contract.Status),
                    ContractDate = contract.ContractDate,
                    CertifiedDate = contract.CertifiedDate,
                    DurationDays = contract.DurationDays,
                    ExtensionDays = contract.ExtensionDays,
                    CommencementDate = contract.CommencementDate,
                    PlannedEndDate = SupervisionRules.PlannedEnd(contract.CommencementDate, contract.CurrentDurationDays),
                    ActualEndDate = contract.ActualEndDate,
                    WarrantyStart = contract.WarrantyStart,
                    WarrantyEnd = contract.WarrantyEnd
                },
                OpenFindings = await _documents.CountOpenFindingsAsync(contract.Id),
                Steps = steps
            };
        }

        /// <summary>ما يرفض به الخادم إضافة هذه الوثيقة الآن (null = لا مانع): المشروع مقفل، أو مرحلة العقد، أو ينقصها ما تُبنى عليه</summary>
        private async Task<string?> CreateProblemAsync(SupervisionDocumentKind kind, ILookup<SupervisionDocumentKind, SupervisionProgressRow> documents, SupervisionContract contract)
        {
            if ((SupervisionRules.LockedReason(contract.Project.Status)
                ?? SupervisionDocumentRules.CreateProblem(kind, contract.Status, contract.CommencementDate, contract.ActualEndDate)) is string problem) return problem;
            return kind switch
            {
                SupervisionDocumentKind.PriceMatch => SupervisionPriceMatchRules.CreateProblem(
                    await _documents.HasArchivedAsync(contract.Id, SupervisionDocumentRules.QuantityKinds), await _contractService.HasItemsAsync(contract.Id)),
                SupervisionDocumentKind.PenaltyLetter => SupervisionPenaltyRules.CreateProblem(contract),
                _ when SupervisionAcceptanceRules.Kinds.Contains(kind) && SupervisionAcceptanceRules.CommitteeOf(kind) is var committee && !documents[committee].Any() =>
                    SupervisionAcceptanceRules.NoCommittee(committee),
                _ => null
            };
        }

        private async Task<SupervisionAcceptanceStepDto> StepAsync(SupervisionDocumentKind kind, ILookup<SupervisionDocumentKind, SupervisionProgressRow> documents,
            SupervisionContract contract, Viewer viewer)
        {
            var rows = documents[kind].ToList();
            var permissions = SupervisionDocumentRules.PermissionsOf(kind);
            var step = new SupervisionAcceptanceStepDto
            {
                Kind = (int)kind,
                KindName = SupervisionRules.Name(kind),
                PaperCode = SupervisionDocumentRules.PaperCode(kind),
                DocumentsCount = rows.Count,
                Done = rows.Any(r => SupervisionAcceptanceRules.IsDone(kind, r.Status, r.Effective))
            };
            // ما أتم الخطوة أولى بالعرض من مسودة بعده
            if ((rows.LastOrDefault(r => SupervisionAcceptanceRules.IsDone(kind, r.Status, r.Effective)) ?? rows.LastOrDefault()) is { } shown)
            {
                (step.Status, step.StatusName, step.DocumentDate) = ((int)shown.Status, SupervisionRules.Name(shown.Status), shown.DocumentDate);
                (step.SignaturesCount, step.SignedCount) = (shown.Signatures, shown.Signed);
                if (viewer.Has(permissions.View)) (step.DocumentId, step.Number) = (shown.DocumentId, shown.Number);
            }

            // محضر أُرشف «مرفوضاً» لا يشغل مكان ما بعده
            var taken = SupervisionAcceptanceRules.IsSingle(kind)
                && rows.Any(r => r.Status != SupervisionDocumentStatus.Archived || SupervisionAcceptanceRules.IsDone(kind, r.Status, r.Effective));
            if (taken) return step;
            var problem = await CreateProblemAsync(kind, documents, contract);
            step.BlockedReason = step.Done ? null : problem;
            step.CanCreate = problem == null && viewer.Has(permissions.Create);
            return step;
        }
    }
}
