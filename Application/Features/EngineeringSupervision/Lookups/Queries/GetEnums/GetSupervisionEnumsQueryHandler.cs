using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.CentralStudies;
using Application.Features.EngineeringSupervision.Dashboards;
using Application.Features.EngineeringSupervision.Visits;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Lookups.Queries.GetEnums
{
    public class GetSupervisionEnumsQueryHandler : IRequestHandler<GetSupervisionEnumsQuery, Dictionary<string, List<SupervisionEnumValueDto>>>
    {
        public Task<Dictionary<string, List<SupervisionEnumValueDto>>> Handle(GetSupervisionEnumsQuery request, CancellationToken ct) =>
            Task.FromResult(new Dictionary<string, List<SupervisionEnumValueDto>>
            {
                ["projectStatus"] = Values<SupervisionProjectStatus>(SupervisionRules.Name),
                ["workType"] = Values<StudyWorkType>(StudyRules.Name),
                ["currency"] = Values<SupervisionCurrency>(SupervisionRules.Name),
                ["contractorKind"] = Values<SupervisionContractorKind>(SupervisionRules.Name),
                ["contractorStatus"] = Values<SupervisionContractorStatus>(SupervisionRules.Name),
                ["contractStatus"] = Values<SupervisionContractStatus>(SupervisionRules.Name),
                ["guaranteeKind"] = Values<SupervisionGuaranteeKind>(SupervisionRules.Name),
                ["guaranteeForm"] = Values<SupervisionGuaranteeForm>(SupervisionRules.Name),
                ["guaranteeStatus"] = Values<SupervisionGuaranteeStatus>(SupervisionRules.Name),
                ["attachmentKind"] = Values<SupervisionAttachmentKind>(SupervisionRules.Name),
                ["documentKind"] = Values<SupervisionDocumentKind>(SupervisionRules.Name),
                ["documentSource"] = Values<SupervisionDocumentSource>(SupervisionRules.Name),
                ["documentStatus"] = Values<SupervisionDocumentStatus>(SupervisionRules.Name),
                ["committeeRole"] = Values<SupervisionCommitteeRole>(SupervisionRules.Name),
                // ما يُختار في كل نموذج: زيارة P_03 وفحوصها، وفحوص تقرير لجنة الجودة PC_02_02
                ["visitType"] = Values<SupervisionVisitType>(SupervisionRules.Name, v => SupervisionVisitRules.IsVisitType((int)v)),
                ["visitState"] = Values<SupervisionVisitState>(SupervisionRules.Name),
                ["checkResult"] = Values<SupervisionCheckResult>(v => SupervisionRules.Name(v), v => SupervisionVisitRules.IsCheckResult((int)v, quality: false)),
                ["qualityCheckResult"] = Values<SupervisionCheckResult>(v => SupervisionRules.Name(v, quality: true),
                    v => SupervisionVisitRules.IsCheckResult((int)v, quality: true)),
                ["checkedReferences"] = Values<SupervisionCheckedReferences>(SupervisionRules.Name, v => v != SupervisionCheckedReferences.None),
                ["findingPriority"] = Values<SupervisionFindingPriority>(SupervisionRules.Name),
                ["findingStatus"] = Values<SupervisionFindingStatus>(SupervisionRules.Name),
                ["followUpResult"] = Values<SupervisionFollowUpResult>(SupervisionRules.Name),
                ["acceptanceResult"] = Values<SupervisionAcceptanceResult>(SupervisionRules.Name),
                ["changeRequester"] = Values<SupervisionChangeRequester>(SupervisionRules.Name),
                ["warningReason"] = Values<SupervisionWarningReason>(SupervisionRules.Name),
                ["evaluationRecommendation"] = Values<SupervisionEvaluationRecommendation>(SupervisionRules.Name),
                ["evaluationGrade"] = Values<SupervisionEvaluationGrade>(SupervisionRules.Name),
                ["tenderPath"] = Values<SupervisionTenderPath>(SupervisionRules.Name),
                ["tenderStatus"] = Values<SupervisionTenderStatus>(SupervisionRules.Name),
                ["tenderPhase"] = Values<SupervisionTenderPhase>(SupervisionRules.Name),
                ["tenderClosingCause"] = Values<SupervisionTenderClosingCause>(SupervisionRules.Name),
                ["waitingStep"] = [.. SupervisionWaitingRules.Steps.Select(s => new SupervisionEnumValueDto((int)s, SupervisionRules.Name(s)))],
                ["deadlineKind"] = Values<SupervisionDeadlineKind>(SupervisionRules.Name),
                ["bidStatus"] = Values<SupervisionBidStatus>(SupervisionRules.Name),
                ["complaintDecision"] = Values<SupervisionComplaintDecision>(SupervisionRules.Name),
                ["signerRole"] = Values<SupervisionSignerRole>(SupervisionRules.Name),
                ["approvalDecision"] = Values<SupervisionApprovalDecision>(SupervisionRules.Name),
                ["entityType"] = Values<SupervisionEntityType>(SupervisionRules.Name),
                ["logAction"] = Values<SupervisionLogAction>(SupervisionRules.Name)
            });

        /// <param name="offered">ما يُعرض للاختيار؛ null = كل القيم</param>
        private static List<SupervisionEnumValueDto> Values<T>(Func<T, string> name, Func<T, bool>? offered = null) where T : struct, Enum =>
            Enum.GetValues<T>().Where(v => offered == null || offered(v)).Select(v => new SupervisionEnumValueDto(Convert.ToInt32(v), name(v))).ToList();
    }
}
