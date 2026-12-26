using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>نسخ جدول الكميات وبنودها</summary>
    public interface ISupervisionBoqService
    {
        /// <summary>النسخة مع مشروعها (بلا البنود)</summary>
        Task<SupervisionBoq?> GetByIdAsync(int id);
        /// <summary>نسخ المشروع بلا بنودها (الأحدث أولاً) مع عددها ومجموعها التقديري</summary>
        Task<List<SupervisionBoqDto>> GetForProjectAsync(int projectId);
        /// <summary>النسخة ببنودها (ما تعاقدت عليه العقود من كل بند يضعه المعالج: SupervisionBoqRules.Contracted)</summary>
        Task<SupervisionBoqDto?> GetDtoAsync(int id);
        /// <summary>تصير هي المعمول بها، ورقمها التالي في المشروع (في معاملة واحدة)</summary>
        Task AddVersionAsync(SupervisionBoq boq);
        Task<bool> InUseAsync(int id);
        /// <summary>يحذفها، وإن كانت المعمول بها صارت أحدث نسخة باقية هي المعمول بها</summary>
        Task DeleteAsync(SupervisionBoq boq);

        /// <summary>بنود بأرقامها مع نسخة كل منها (لربط بنود العقد)</summary>
        Task<List<SupervisionBoqItem>> GetItemsAsync(IReadOnlyCollection<int> itemIds);
        /// <summary>بنود النسخة المعمول بها (لربط بنود العقد المستوردة بأكوادها)</summary>
        Task<List<SupervisionBoqItem>> GetCurrentItemsAsync(int projectId);
        /// <summary>أكواد بنود هذه النسخ كلها (لحساب ما تعاقدت عليه عقود على نسخ أخرى)</summary>
        Task<List<SupervisionBoqItemCode>> GetItemCodesAsync(IReadOnlyCollection<int> boqIds);
    }
}
