using Application.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.CentralStudies;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Findings;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Queries.GetSheet
{
    /// <summary>ما يُعبَّأ مسبقاً في نموذج P_03 قبل الخروج: لا إنترنت في الموقع، فتخرج الملاحظات المفتوحة مع الورقة</summary>
    public class GetSupervisionVisitSheetQueryHandler : IRequestHandler<GetSupervisionVisitSheetQuery, SupervisionVisitSheetDto>
    {
        private readonly ISupervisionProjectService _projects;
        private readonly ISupervisionVisitService _visits;
        private readonly ISupervisionFindingService _findings;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public GetSupervisionVisitSheetQueryHandler(ISupervisionProjectService projects, ISupervisionVisitService visits, ISupervisionFindingService findings,
            SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _projects = projects;
            _visits = visits;
            _findings = findings;
            _documents = documents;
            _kit = kit;
        }

        public async Task<SupervisionVisitSheetDto> Handle(GetSupervisionVisitSheetQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.FieldVisit);
            var project = (await _projects.GetDtoAsync(document.ProjectId!.Value))!;
            var (visit, contract, now) = (document.Visit!, document.Contract!, DateTime.Now);
            var findings = await _findings.GetOpenAsync(contract.Id);
            foreach (var finding in findings) SupervisionFindingRules.Complete(finding, now);
            return new SupervisionVisitSheetDto
            {
                Document = await _documents.HeaderAsync(document.Id, viewer),
                VisitTypeName = SupervisionRules.Name(visit.VisitType),
                PlannedAt = visit.PlannedAt,
                PlannedAtHijri = StudyRules.Hijri(visit.PlannedAt),
                PreviousVisitAt = await _visits.GetPreviousAsync(contract.Id, document.Id, visit.PlannedAt),
                OwnerName = project.OwnerName,
                SubOwnerName = project.SubOwnerName,
                ExecutingBranchName = project.ExecutingBranchName,
                SiteName = project.SiteName,
                GovernorateName = Governorates.NameOf(project.GovernorateCode),
                Area = project.Area,
                WorkTypeName = StudyRules.Name((StudyWorkType)project.WorkType),
                ElapsedPercent = SupervisionRules.ElapsedPercent(contract.CommencementDate, contract.CurrentDurationDays, visit.PlannedAt),
                OpenFindings = findings.Where(f => f.OpenedInDocumentId != document.Id).ToList()
            };
        }
    }
}
