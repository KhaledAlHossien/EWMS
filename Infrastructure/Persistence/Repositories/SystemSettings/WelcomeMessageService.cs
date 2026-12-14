using Application.Interfaces.SystemSettings;
using Domain.Entities.SystemSettings;
using Domain.Enums.SystemSettings;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.SystemSettings
{
    /// <summary>الرسائل الترحيبية ورسائل الدوام: جدول صغير، والاختيار العشوائي عند الدخول يجري في قاعدة البيانات</summary>
    public class WelcomeMessageService : IWelcomeMessageService
    {
        private readonly DataContext _context;

        public WelcomeMessageService(DataContext context)
        {
            _context = context;
        }

        public async Task<List<WelcomeMessage>> GetAllAsync(WorkdayPeriod? period = null, WelcomeMessageCategory? category = null, bool? isActive = null)
        {
            var query = _context.WelcomeMessages.AsNoTracking();
            if (period.HasValue) query = query.Where(m => m.Period == period.Value);
            if (category.HasValue) query = query.Where(m => m.Category == category.Value);
            if (isActive.HasValue) query = query.Where(m => m.IsActive == isActive.Value);
            return await query.OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id).ToListAsync();
        }

        public async Task<WelcomeMessage?> GetByIdAsync(int id) =>
            await _context.WelcomeMessages.FirstOrDefaultAsync(m => m.Id == id);

        public async Task AddAsync(WelcomeMessage message)
        {
            await _context.WelcomeMessages.AddAsync(message);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(WelcomeMessage message)
        {
            _context.WelcomeMessages.Update(message);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(WelcomeMessage message)
        {
            _context.WelcomeMessages.Remove(message);
            await _context.SaveChangesAsync();
        }

        // ORDER BY NEWID(): عشوائي لكل صف (لا EF.Functions.Random، فـ RAND() تُحسب مرة واحدة للاستعلام كله)
        public async Task<WelcomeMessage?> GetRandomActiveAsync(DayOfWeek day, bool isRamadan) =>
            await ActiveFor(day, isRamadan)
                .Where(m => m.Period == WorkdayPeriod.Login)
                .OrderBy(m => Guid.NewGuid())
                .FirstOrDefaultAsync();

        public async Task<List<WelcomeMessage>> GetActiveForDayAsync(DayOfWeek day, bool isRamadan) =>
            await ActiveFor(day, isRamadan).OrderBy(m => m.Period).ThenBy(m => m.Id).ToListAsync();

        // المفعّلة التي يطابق قناعها اليوم (0 = كل الأيام) وموسمها رمضان/غيره — نفس WorkdayCalendar.MessageMatchesDay/SeasonMatches
        private IQueryable<WelcomeMessage> ActiveFor(DayOfWeek day, bool isRamadan)
        {
            var bit = 1 << (int)day;
            var season = isRamadan ? MessageSeason.Ramadan : MessageSeason.NotRamadan;
            return _context.WelcomeMessages.AsNoTracking()
                .Where(m => m.IsActive
                    && (m.DaysOfWeek == 0 || (m.DaysOfWeek & bit) != 0)
                    && (m.Season == MessageSeason.Any || m.Season == season));
        }
    }
}
