using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public interface ISupervisionSettingsService
    {
        /// <summary>إعدادات الفرع المحفوظة (متتبَّعة، مع اسم من عدّلها)، أو null = القيم الافتراضية</summary>
        Task<SupervisionSettings?> GetAsync(int branchId);
        /// <summary>يضيف السطر في أول حفظ، ويحدّثه بعدها</summary>
        Task SaveAsync(SupervisionSettings settings, bool isNew, byte[]? expectedRowVersion = null);
    }
}
