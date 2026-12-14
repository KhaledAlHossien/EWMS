using System.Security.Claims;
using Application.Interfaces.Identity;
using Domain.Entities.Identity;
using Infrastructure.Persistence.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.Identity
{
    public class UserService : IUserService
    {
        private readonly DataContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        private readonly ILiveSessions _liveSessions;

        public UserService(DataContext context, IHttpContextAccessor httpContextAccessor, ILiveSessions liveSessions)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _liveSessions = liveSessions;
        }

        // المستخدم الحالي من التوكن
        public int UserId
        {
            get
            {
                var userId = _httpContextAccessor.HttpContext?
                    .User?
                    .FindFirst(ClaimTypes.NameIdentifier)?
                    .Value;

                return string.IsNullOrEmpty(userId) ? 0 : int.Parse(userId);
            }
        }

        public async Task RevokeSessionsAsync(int userId)
        {
            await _context.UserTokens
                .Where(t => t.UserId == userId && !t.IsRevoked)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsRevoked, true));
            _liveSessions.CloseUser(userId);
        }

        public async Task<User?> GetByIdAsync(int id)
        {
            return await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Department)
                .Include(u => u.Office)
                .Include(u => u.Branch)
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<List<User>> GetAllAsync()
        {
            return await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Department)
                .Include(u => u.Office)
                .Include(u => u.Branch)
                .ToListAsync();
        }

        public async Task AddAsync(User user)
        {
            await _context.Users.AddAsync(user);
            await SaveChangesAsync();
        }

        public async Task UpdateAsync(User user)
        {
            _context.Users.Update(user);
            await SaveChangesAsync();
        }

        public async Task<bool> DeleteAsync(User user)
        {
            _context.Users.Remove(user);
            return await SaveChangesAsync();
        }

        public async Task<bool> SaveChangesAsync()
        {
            return (await _context.SaveChangesAsync()) > 0;
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            return await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Department)
                .Include(u => u.Office)
                .Include(u => u.Branch)
                .FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<User?> GetWithDetailsAsync(int id)
        {
            return await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Department)
                .Include(u => u.Office)
                .Include(u => u.Branch)
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<bool> IsPersonalIdNumberUniqueAsync(string personalIdNumber, int? excludeId = null)
        {
            return !await _context.Users
                .AnyAsync(u => u.PersonalIdNumber == personalIdNumber && u.Id != excludeId);
        }

        public async Task<bool> IsEmailUniqueAsync(string email, int? excludeId = null)
        {
            return !await _context.Users
                .AnyAsync(u => u.Email == email && u.Id != excludeId);
        }

        public async Task<List<User>> GetByDepartmentAsync(int departmentId)
        {
            return await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Department)
                .Include(u => u.Office)
                .Include(u => u.Branch)
                .Where(u => u.DepartmentId == departmentId)
                .ToListAsync();
        }

        public async Task<List<User>> GetByOfficeAsync(int officeId)
        {
            return await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Department)
                .Include(u => u.Office)
                .Include(u => u.Branch)
                .Where(u => u.OfficeId == officeId)
                .ToListAsync();
        }

        public async Task<List<User>> GetByBranchAsync(int branchId)
        {
            return await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Department)
                .Include(u => u.Office)
                .Include(u => u.Branch)
                .Where(u => u.BranchId == branchId)
                .ToListAsync();
        }

    }
}
