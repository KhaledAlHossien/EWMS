using Application.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.CentralStudies;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Queries.GetPrint
{
    /// <summary>الجزء المشترك لطباعة وثيقة. لكل توقيع صورته المحفوظة وقت القرار: إعادة الطباعة بعد سنة تعطي الورقة نفسها</summary>
    public class GetSupervisionDocumentPrintQueryHandler : IRequestHandler<GetSupervisionDocumentPrintQuery, SupervisionDocumentPrintDto>
    {
        private readonly ISupervisionProjectService _projects;
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionApprovalService _approvals;
        private readonly ISupervisionAcceptanceService _acceptances;
        private readonly ISupervisionChangeService _changes;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public GetSupervisionDocumentPrintQueryHandler(ISupervisionProjectService projects, ISupervisionDocumentService service, ISupervisionApprovalService approvals,
            ISupervisionAcceptanceService acceptances, ISupervisionChangeService changes, SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _projects = projects;
            _service = service;
            _approvals = approvals;
            _acceptances = acceptances;
            _changes = changes;
            _documents = documents;
            _kit = kit;
        }

        public async Task<SupervisionDocumentPrintDto> Handle(GetSupervisionDocumentPrintQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadAsync(request.Id, viewer);
            var header = await _documents.HeaderAsync(document.Id, viewer);
            var project = document.ProjectId is int projectId ? await _projects.GetDtoAsync(projectId) : null;
            var ended = document.ContractId is int contractId ? await _service.GetArchivedAsync(contractId, SupervisionDocumentKind.EndOfWorks) : null;
            SupervisionContractStatus? stage = document.Contract is { } contract
                ? SupervisionDocumentRules.StatusOn(document.Kind, document.DocumentDate, contract, await _acceptances.GetAcceptedDatesAsync(contract.Id)) : null;
            int? duration = document.Contract is { } timed ? timed.DurationDays + await _changes.GetExtensionAsync(timed.Id, document.DocumentDate, document.Id) : null;
            var images = header.Signatures.Any(s => s.HasSignature) ? await _approvals.GetImagesAsync(document.Id) : [];
            return new SupervisionDocumentPrintDto
            {
                Document = header,
                BranchName = document.Branch.Name,
                DocumentDateHijri = StudyRules.Hijri(header.DocumentDate),
                OwnerName = project?.OwnerName,
                SubOwnerName = project?.SubOwnerName,
                ExecutingBranchName = project?.ExecutingBranchName,
                SiteName = project?.SiteName,
                GovernorateName = project == null ? null : Governorates.NameOf(project.GovernorateCode),
                Area = project?.Area,
                WorkTypeName = project == null ? null : StudyRules.Name((StudyWorkType)project.WorkType),
                ExecutionOrderNumber = project?.ExecutionOrderNumber,
                ExecutionOrderDate = project?.ExecutionOrderDate,
                EndOfWorksNumber = ended?.Number,
                EndOfWorksDate = ended?.Date,
                ContractStatusAtDate = (int?)stage,
                ContractStatusAtDateName = stage is { } status ? SupervisionRules.Name(status) : null,
                DurationDaysAtDate = duration,
                PlannedEndAtDate = duration is int days ? SupervisionRules.PlannedEnd(document.Contract!.CommencementDate, days) : null,
                Signatures = header.Signatures.Select(s => new SupervisionPrintSignatureDto
                {
                    Signature = s,
                    DecidedAtHijri = s.DecidedAt is DateTime at ? StudyRules.Hijri(at) : null,
                    Image = images.GetValueOrDefault(s.Id)
                }).ToList()
            };
        }
    }
}
