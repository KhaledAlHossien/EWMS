using Application.Interfaces.SystemSettings;
using Domain.Entities.SystemSettings;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.SystemSettings
{
    /// <summary>إعدادات الدوام ومواقيت الصلاة: صف واحد (Id = 1) تُدخله الـ migration؛ غيابه = القيم الافتراضية</summary>
    public class WorkdaySettingsService : IWorkdaySettingsService
    {
        private readonly DataContext _context;
        private WorkdaySettings? _cached;

        public WorkdaySettingsService(DataContext context)
        {
            _context = context;
        }

        public async Task<WorkdaySettings> GetAsync() =>
            _cached ??= await _context.WorkdaySettings.AsNoTracking().FirstOrDefaultAsync(s => s.Id == WorkdaySettings.SingletonId)
                        ?? WorkdaySettings.Defaults();

        public async Task SaveAsync(WorkdaySettings settings)
        {
            settings.Id = WorkdaySettings.SingletonId;
            var exists = await _context.WorkdaySettings.AnyAsync(s => s.Id == WorkdaySettings.SingletonId);
            if (exists) _context.WorkdaySettings.Update(settings);
            else await _context.WorkdaySettings.AddAsync(settings);
            await _context.SaveChangesAsync();
            _context.Entry(settings).State = EntityState.Detached;
            _cached = settings;
        }
    }
}
