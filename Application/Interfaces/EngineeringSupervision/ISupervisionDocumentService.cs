using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>رؤوس الوثائق بكل أنواعها (تفاصيل الزيارة والحصر والمواد في خدماتها)</summary>
    public interface ISupervisionDocumentService
    {
        /// <summary>متتبَّعة بمشروعها وعقدها ومقاوله ومن عليها وأعضاء لجنتها، ومع تفاصيل نوعها دون سطورها</summary>
        Task<SupervisionDocument?> GetByIdAsync(int id);
        /// <param name="viewerId">لعلم «اسمي عليها»</param>
        Task<SupervisionDocumentDto?> GetDtoAsync(int id, int viewerId);
        /// <summary>رؤوس بأرقامها (لقوائم الزيارات والمحاضر)</summary>
        Task<Dictionary<int, SupervisionDocumentDto>> GetDtosAsync(IReadOnlyCollection<int> ids, int viewerId);
        /// <param name="kinds">الأنواع التي يراها المستخدم</param>
        Task<(List<SupervisionDocumentDto> Items, int Total)> SearchAsync(SupervisionDocumentFilterDto filter, int? branchLimit,
            IReadOnlyCollection<SupervisionDocumentKind> kinds, int viewerId, int page, int pageSize);
        /// <summary>من على كل وثيقة بترتيبهم</summary>
        Task<Dictionary<int, List<SupervisionPersonDto>>> GetPeopleAsync(IReadOnlyCollection<int> ids);
        Task<List<SupervisionCommitteeMemberDto>> GetMembersAsync(int id);

        Task<bool> HasAttachmentsAsync(int id);
        /// <summary>للعقد وثيقة مؤرشفة من هذا النوع</summary>
        Task<bool> HasArchivedAsync(int contractId, SupervisionDocumentKind kind);
        Task<int> CountOpenFindingsAsync(int contractId);

        Task AddAsync(SupervisionDocument document);
        Task UpdateAsync(SupervisionDocument document, byte[]? expectedRowVersion = null);
        Task DeleteAsync(SupervisionDocument document);
    }
}
