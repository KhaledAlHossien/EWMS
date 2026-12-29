using Application.Interfaces.EngineeringSupervision;
using Infrastructure.Persistence.Data;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionRetry : ISupervisionRetry
    {
        private const int MaxAttempts = 15;

        private readonly DataContext _context;

        public SupervisionRetry(DataContext context) => _context = context;

        public async Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken ct = default)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return await work();
                }
                catch (SupervisionConflictException ex) when (!ex.IsStale && attempt < MaxAttempts)
                {
                    _context.ChangeTracker.Clear();
                    await Task.Delay(Random.Shared.Next(10, 40) * attempt, ct);
                }
            }
        }
    }
}
