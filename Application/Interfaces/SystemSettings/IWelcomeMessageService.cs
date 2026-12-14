using Domain.Entities.SystemSettings;
using Domain.Enums.SystemSettings;

namespace Application.Interfaces.SystemSettings
{
    /// <summary>الرسائل الترحيبية ورسائل الدوام (إعدادات النظام)</summary>
    public interface IWelcomeMessageService
    {
        /// <summary>كل الرسائل (مع فلاتر اختيارية)، الأحدث أولاً</summary>
        Task<List<WelcomeMessage>> GetAllAsync(WorkdayPeriod? period = null, WelcomeMessageCategory? category = null, bool? isActive = null);
        Task<WelcomeMessage?> GetByIdAsync(int id);
        Task AddAsync(WelcomeMessage message);
        Task UpdateAsync(WelcomeMessage message);
        Task DeleteAsync(WelcomeMessage message);

        /// <summary>
        /// رسالة الدخول: واحدة مفعّلة من الفترة Login يطابق قناعُ أيامها اليومَ وموسمُها رمضان/غيره،
        /// يختارها SQL Server عشوائياً (NEWID)، أو null إن لم توجد
        /// </summary>
        Task<WelcomeMessage?> GetRandomActiveAsync(DayOfWeek day, bool isRamadan);

        /// <summary>مكتبة اليوم: كل المفعّلة (كل الفترات) المطابقة لليوم والموسم، مرتّبة بالفترة ثم الرقم</summary>
        Task<List<WelcomeMessage>> GetActiveForDayAsync(DayOfWeek day, bool isRamadan);
    }
}
