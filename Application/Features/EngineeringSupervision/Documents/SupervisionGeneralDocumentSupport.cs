using Application.DTOs.Request.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>نموذج الوثائق العامة (برأسها فقط): ما يلزم كل نوع، وتطبيقه في الإضافة والتعديل</summary>
    public class SupervisionGeneralDocumentSupport
    {
        private readonly SupervisionDocumentSupport _support;

        public SupervisionGeneralDocumentSupport(SupervisionDocumentSupport support) => _support = support;

        public async Task ApplyAsync(SupervisionDocumentFormDto dto, SupervisionDocument document)
        {
            var kind = document.Kind;
            if (SupervisionDocumentRules.FormProblem(kind, dto, document.ContractId != null, DateTime.Today) is string problem)
                throw new InvalidOperationException(problem);
            SupervisionDocumentSupport.ApplyHeader(document, dto.Source, dto.PaperNumber, dto.DocumentDate, dto.Summary);
            // حقل لا يخص النوع يُهمل ولا يُحفظ
            document.EffectiveDate = SupervisionDocumentRules.IsMilestone(kind) ? dto.EffectiveDate?.Date : null;
            document.SiteHandoverDate = kind is SupervisionDocumentKind.SiteReceipt or SupervisionDocumentKind.Commencement ? dto.SiteHandoverDate?.Date : null;
            await _support.SetPeopleAsync(document, dto.People);
            if (kind == SupervisionDocumentKind.ExecutionCommittee) await _support.SetMembersAsync(document, dto.Members ?? []);
        }

        /// <summary>التعديل والحذف من صفحة الوثائق للأنواع العامة وحدها</summary>
        public static void EnsureGeneral(SupervisionDocument document)
        {
            if (!SupervisionDocumentRules.IsGeneral(document.Kind))
                throw new InvalidOperationException($"{SupervisionRules.Name(document.Kind)} يُعدَّل ويُحذف من صفحته");
        }
    }
}
