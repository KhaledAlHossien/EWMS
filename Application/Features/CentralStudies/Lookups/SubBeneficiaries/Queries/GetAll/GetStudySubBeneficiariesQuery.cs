using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Lookups.SubBeneficiaries.Queries.GetAll
{
    /// <summary>الجهات الفرعية (كل المؤسسة) — mainBeneficiaryId لجهات جهة رئيسية واحدة (قائمة الطلب)</summary>
    public record GetStudySubBeneficiariesQuery(int? MainBeneficiaryId, bool ActiveOnly) : IRequest<List<StudySubBeneficiaryDto>>;
}
