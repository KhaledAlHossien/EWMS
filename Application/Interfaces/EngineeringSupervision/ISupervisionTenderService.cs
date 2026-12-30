using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>عمليات التعاقد: من الطلب إلى الترسية والعقد (عروضها في ISupervisionBidService)</summary>
    public interface ISupervisionTenderService
    {
        /// <summary>متتبَّعة بمشروعها ومعاييرها وعروضها ومقاوليها (بلا بنودها: LoadItemsAsync)</summary>
        Task<SupervisionTender?> GetByIdAsync(int id);
        /// <summary>بنود العملية المتتبَّعة مع بند جدول الكميات ونسخته</summary>
        Task LoadItemsAsync(SupervisionTender tender);
        /// <summary>كل الحقول، ومنها الكلفة التقديرية والسعر السري: من لا يراهما يحجبهما المعالج</summary>
        Task<SupervisionTenderDto?> GetDtoAsync(int id);
        /// <param name="withEstimates">من لا يرى الأسعار التقديرية لا تصله في البنود</param>
        Task<List<SupervisionTenderItemDto>> GetItemsAsync(int id, bool withEstimates);
        Task<List<SupervisionTenderCriterionDto>> GetCriteriaAsync(int id);
        /// <summary>محاضرها وكتب ترسيتها وإخطاراتها غير الملغاة، الأقدم أولاً</summary>
        Task<List<SupervisionTenderPaperDto>> GetPapersAsync(int id);
        Task<(List<SupervisionTenderDto> Items, int Total)> SearchAsync(SupervisionTenderFilterDto filter, int? branchLimit, int page, int pageSize);

        Task<bool> HasAttachmentsAsync(int id);
        /// <summary>عقدها القائم (الملغى لا يُحسب)؛ null = لم يُنشأ</summary>
        Task<SupervisionTenderContractRow?> GetContractAsync(int id);
        /// <summary>رقم العملية التي أعادت طرحها؛ null = لم تُعد</summary>
        Task<string?> GetRetenderNumberAsync(int id);
        Task<int> CountPendingComplaintsAsync(int id);
        /// <summary>تأمينات أولية محجوزة لعروض لم تعد تنافس (كلها بعد انتهاء العملية)</summary>
        Task<int> CountIdleGuaranteesAsync(int id);

        /// <summary>يمسح نتيجة المغلف الفني من عروضها المتتبَّعة (تراجع عن محضر الوثائق): الناجح والراسب يعودان مؤهلين</summary>
        Task ClearTechnicalAsync(SupervisionTender tender);
        /// <summary>إخطارات الترسية التي لم تُؤرشف، متتبَّعة</summary>
        Task<List<SupervisionDocument>> GetOpenNoticesAsync(int id);
        Task AddAsync(SupervisionTender tender);
        /// <summary>العملية متتبَّعة، ومعها ما تغيّر في عروضها: حفظ واحد</summary>
        Task UpdateAsync(SupervisionTender tender, byte[]? expectedRowVersion = null);
        Task DeleteAsync(SupervisionTender tender);
        /// <summary>العقد المنشأ من ترسيتها، مع رمز تزامنها في الحفظ نفسه</summary>
        Task AddContractAsync(SupervisionTender tender, SupervisionContract contract, byte[]? expectedRowVersion);

        // ==================== التنبيه الدوري ====================
        /// <summary>
        /// في الاستلام وينتهي تقديمها حتى <paramref name="closingUntil"/>، أو مرساة وتنتهي مهلة فائزها حتى <paramref name="awardUntil"/>،
        /// أو انتهت مهلة الاعتراض عليها أو مهلة فائزها قبل اليوم
        /// </summary>
        Task<List<SupervisionTenderAlertRow>> GetAlertRowsAsync(DateTime closingUntil, DateTime awardUntil, DateTime today);
        /// <summary>للفرع لجنة فض من هذا النوع سارية (قرار مؤرشف لم تنته مدته) في هذا اليوم</summary>
        Task<bool> HasCommitteeAsync(int branchId, SupervisionDocumentKind kind, DateTime day);
        /// <summary>ما أُرسل منها وحده؛ وغيره يبقى كما هو</summary>
        Task MarkAlertsAsync(int id, DateTime? committee = null, DateTime? opening = null, DateTime? signing = null, DateTime? deadline = null);
    }
}
