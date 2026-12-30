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
        /// <summary>الأسماء على كل ورقة بترتيبهم (دون التواقيع الإلكترونية)</summary>
        Task<Dictionary<int, List<SupervisionPersonDto>>> GetPeopleAsync(IReadOnlyCollection<int> ids);
        Task<List<SupervisionCommitteeMemberDto>> GetMembersAsync(int id);
        /// <summary>ما في الوثيقة الإلكترونية، لفحص اكتمالها قبل إرسالها</summary>
        Task<SupervisionDocumentContent> GetContentAsync(int id);

        Task<bool> HasAttachmentsAsync(int id);
        /// <summary>للعقد وثيقة مؤرشفة من هذه الأنواع</summary>
        Task<bool> HasArchivedAsync(int contractId, IReadOnlyCollection<SupervisionDocumentKind> kinds);
        /// <summary>آخر وثيقة مؤرشفة من هذا النوع على العقد كما يُشار إليها؛ null = لا شيء</summary>
        Task<SupervisionPaperRow?> GetArchivedAsync(int contractId, SupervisionDocumentKind kind);
        /// <summary>
        /// قرارات تشكيل غير ملغاة من هذا النوع لقائمة الاختيار: لعقد، أو بلا عقد لفرع (لجنتا الفض). المؤرشف أولاً ثم ما ينتظر التواقيع،
        /// والأحدث منها
        /// </summary>
        Task<List<SupervisionDocumentPickDto>> GetCommitteesAsync(SupervisionDocumentKind committee, int branchId, int? contractId);
        Task<int> CountOpenFindingsAsync(int contractId);
        /// <summary>آخر وثيقة غير ملغاة من هذا النوع على العقد غير <paramref name="exceptId"/>، بحالتها؛ null = لا شيء</summary>
        Task<SupervisionOtherDocumentRow?> GetOtherAsync(int contractId, SupervisionDocumentKind kind, int exceptId);
        /// <summary>وثيقة سارية (بانتظار التواقيع أو مؤرشفة) بُنيت على هذه المؤرشفة أو على مرحلة العقد التي أوصلته إليها؛ null = لا شيء</summary>
        Task<SupervisionDependantRow?> GetLiveDependantAsync(SupervisionDocument document);
        /// <summary>كل وثيقة تشير إليها ولو مسودة (محضر على قرار لجنته، ومطابقة على تقرير كمياتها): لا تُحذف قبلها</summary>
        Task<List<SupervisionDependantRow>> GetUsingAsync(int id);

        Task AddAsync(SupervisionDocument document);
        Task UpdateAsync(SupervisionDocument document, byte[]? expectedRowVersion = null);
        Task DeleteAsync(SupervisionDocument document);
    }
}
