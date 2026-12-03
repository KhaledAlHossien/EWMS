using Domain.Entities;

namespace Application.Interfaces
{
    /// <summary>الرسائل الترحيبية (إعدادات النظام): رسالة عشوائية من المفعّلة مع كل تسجيل دخول</summary>
    public interface IWelcomeMessageService
    {
        /// <summary>كل الرسائل، الأحدث أولاً</summary>
        Task<List<WelcomeMessage>> GetAllAsync();
        Task<WelcomeMessage?> GetByIdAsync(int id);
        Task AddAsync(WelcomeMessage message);
        Task UpdateAsync(WelcomeMessage message);
        Task DeleteAsync(WelcomeMessage message);

        /// <summary>رسالة مفعّلة يختارها SQL Server عشوائياً (NEWID)، أو null إن لم توجد</summary>
        Task<WelcomeMessage?> GetRandomActiveAsync();
    }
}
