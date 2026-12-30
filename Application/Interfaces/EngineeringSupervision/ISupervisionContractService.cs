using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public interface ISupervisionContractService
    {
        /// <summary>متتبَّع مع مشروعه ومقاوله، ومع بنوده عند الطلب</summary>
        Task<SupervisionContract?> GetByIdAsync(int id, bool withItems = false);
        Task<SupervisionContractDto?> GetDtoAsync(int id);
        Task<(List<SupervisionContractDto> Items, int Total)> SearchAsync(SupervisionContractFilterDto filter, int? branchLimit, int page, int pageSize);
        /// <summary>بنود العقد وكمية كل بند في جدول الكميات (ما أخذته منه العقود الأخرى يضعه المعالج)</summary>
        Task<List<SupervisionContractItemDto>> GetItemsAsync(int contractId);
        /// <summary>كل بند من جدول الكميات (بنسخه كلها) تعاقدت عليه عقود المشروع غير الملغاة ولا المفسوخة</summary>
        Task<List<SupervisionContractedRow>> GetContractedAsync(int projectId);
        Task<bool> NumberExistsAsync(string number, int? excludeId = null);
        /// <summary>في المشروع عقد بالليرة يدخل في متوسط إنجازه (موقّع غير مفسوخ)</summary>
        Task<bool> HasSignedSypAsync(int projectId);
        Task<bool> HasItemsAsync(int contractId);
        /// <summary>له كفالات أو وثائق أو مرفقات (لا يُحذف)</summary>
        Task<bool> HasContentAsync(int contractId);
        /// <summary>بنوده المستعملة في محاضر الحصر أو مطابقة الكشوف أو الزيارات أو الملاحظات (لا تُحذف منه)</summary>
        Task<HashSet<int>> GetUsedItemIdsAsync(int contractId, int? exceptChangeId = null);
        Task AddAsync(SupervisionContract contract);
        Task UpdateAsync(SupervisionContract contract, byte[]? expectedRowVersion = null);
        Task DeleteAsync(SupervisionContract contract);

        /// <summary>عقود قيد التنفيذ في مشاريع جارية لم يُرسل تنبيه انتهاء مدتها (التنبيه الدوري)</summary>
        Task<List<SupervisionContractTimeRow>> GetTimeRowsAsync();
        /// <param name="level">درجة SupervisionRules.TimeAlert التي أُرسلت</param>
        Task MarkTimeAlertAsync(int contractId, int level);
        /// <summary>عقود مستلمة مؤقتاً ينتهي ضمانها حتى هذا اليوم، بلا قرار لجنة استلام نهائي بعد، ولم يُنبَّه عنها</summary>
        Task<List<SupervisionWarrantyRow>> GetWarrantyRowsAsync(DateTime until);
        Task MarkWarrantyAlertAsync(int contractId, DateTime at);
        /// <summary>في مشاريع جارية، بلا ما موعد توقيعه مهلة الفائز في عمليته</summary>
        Task<List<SupervisionContractStepRow>> GetStepRowsAsync();
        Task MarkStepAlertAsync(int contractId, DateTime at);
        /// <summary>ظهر بدء المقاول بالعمل: أعمال جارية أو نسبة إنجاز في زيارة، أو محضر حصر بعد المباشرة</summary>
        Task<bool> HasStartedAsync(int contractId);
    }
}
