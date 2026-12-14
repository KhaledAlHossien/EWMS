using Domain.Entities.SystemSettings;

namespace Application.Interfaces.SystemSettings
{
    /// <summary>إعدادات الدوام ومواقيت الصلاة للمؤسسة كلها (صف واحد Id = 1)</summary>
    public interface IWorkdaySettingsService
    {
        /// <summary>الإعدادات بلا تتبّع (مخزّنة طوال الطلب)؛ إن غاب الصف تُرجع القيم الافتراضية</summary>
        Task<WorkdaySettings> GetAsync();
        /// <summary>يحفظ الصف (يُنشئه إن غاب)</summary>
        Task SaveAsync(WorkdaySettings settings);
    }
}
