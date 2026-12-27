using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.CentralStudies;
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
                ["visitType"] = Values<SupervisionVisitType>(SupervisionRules.Name),
                ["visitState"] = Values<SupervisionVisitState>(SupervisionRules.Name),
                ["checkResult"] = Values<SupervisionCheckResult>(SupervisionRules.Name),
                ["findingPriority"] = Values<SupervisionFindingPriority>(SupervisionRules.Name),
                ["findingStatus"] = Values<SupervisionFindingStatus>(SupervisionRules.Name),
                ["followUpResult"] = Values<SupervisionFollowUpResult>(SupervisionRules.Name),
                ["entityType"] = Values<SupervisionEntityType>(SupervisionRules.Name),
                ["logAction"] = Values<SupervisionLogAction>(SupervisionRules.Name)
            });

        private static List<SupervisionEnumValueDto> Values<T>(Func<T, string> name) where T : struct, Enum =>
            Enum.GetValues<T>().Select(v => new SupervisionEnumValueDto(Convert.ToInt32(v), name(v))).ToList();
    }
}
