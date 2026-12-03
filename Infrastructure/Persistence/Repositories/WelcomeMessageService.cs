using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories
{
    /// <summary>الرسائل الترحيبية: جدول صغير، والاختيار العشوائي عند الدخول يجري في قاعدة البيانات</summary>
    public class WelcomeMessageService : IWelcomeMessageService
    {
        private readonly DataContext _context;

        public WelcomeMessageService(DataContext context)
        {
            _context = context;
        }

        public async Task<List<WelcomeMessage>> GetAllAsync() =>
            await _context.WelcomeMessages.AsNoTracking()
                .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
                .ToListAsync();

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
        public async Task<WelcomeMessage?> GetRandomActiveAsync() =>
            await _context.WelcomeMessages.AsNoTracking()
                .Where(m => m.IsActive)
                .OrderBy(m => Guid.NewGuid())
                .FirstOrDefaultAsync();
    }
}
