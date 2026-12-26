using Application.DTOs.Response.MapLayers;
using Application.Features.CentralStudies;
using Application.Features.EngineeringSupervision;
using Application.Interfaces.MapLayers;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.MapLayers
{
    /// <summary>
    /// مزوّد «مشاريع الإشراف» لخرائط الفروع: مواقع مشاريع فرع الإشراف وعدد المشاريع في كل موقع، بفلاتر الحالة ونوع العمل
    /// والفرع التنفيذي. المشاريع الملغاة لا تظهر ما لم تُطلب في فلتر الحالة صراحةً، ومشروع بلا موقع لا يظهر.
    /// </summary>
    public class SupervisionMapLayerProvider : IMapLayerProvider
    {
        public const string ProviderKey = "supervision";
        private const string Status = "status", WorkType = "workType", ExecutingBranch = "executingBranch";
        private static readonly string[] Keys = [Status, WorkType, ExecutingBranch];

        private readonly DataContext _context;

        public SupervisionMapLayerProvider(DataContext context) => _context = context;

        public string Key => ProviderKey;
        public string Title => "مشاريع الإشراف";
        public string Unit => "مشروع";
        public IReadOnlyCollection<string> FilterKeys => Keys;

        public async Task<List<MapSourceFilterDto>> GetFiltersAsync(int branchId)
        {
            var executing = await _context.SupervisionExecutingBranches.AsNoTracking()
                .Where(b => b.BranchId == branchId).OrderBy(b => b.Name)
                .Select(b => new MapSourceOptionDto(b.Id.ToString(), b.Name)).ToListAsync();
            return
            [
                new()
                {
                    Key = Status, Label = "حالة المشروع",
                    Options = Enum.GetValues<SupervisionProjectStatus>()
                        .Select(s => new MapSourceOptionDto(((int)s).ToString(), SupervisionRules.Name(s))).ToList()
                },
                new()
                {
                    Key = WorkType, Label = "نوع العمل",
                    Options = Enum.GetValues<StudyWorkType>()
                        .Select(s => new MapSourceOptionDto(((int)s).ToString(), StudyRules.Name(s))).ToList()
                },
                new() { Key = ExecutingBranch, Label = "الفرع التنفيذي", Options = executing }
            ];
        }

        public async Task<List<MapSiteDto>> GetSitesAsync(int branchId, IReadOnlyDictionary<string, List<string>> filter)
        {
            var query = _context.SupervisionProjects.AsNoTracking().Where(p => p.BranchId == branchId && p.SiteId != null);

            if (MapLayerProviderQueries.Ints(filter, Status) is { Count: > 0 } statuses)
            {
                var values = statuses.Select(s => (SupervisionProjectStatus)s).ToList();
                query = query.Where(p => values.Contains(p.Status));
            }
            else
                query = query.Where(p => p.Status != SupervisionProjectStatus.Cancelled);

            if (MapLayerProviderQueries.Ints(filter, WorkType) is { Count: > 0 } workTypes)
            {
                var values = workTypes.Select(s => (StudyWorkType)s).ToList();
                query = query.Where(p => values.Contains(p.WorkType));
            }
            if (MapLayerProviderQueries.Ints(filter, ExecutingBranch) is { Count: > 0 } executing)
                query = query.Where(p => executing.Contains(p.ExecutingBranchId));

            var perSite = await query
                .GroupBy(p => p.SiteId!.Value)
                .Select(g => new { SiteId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.SiteId, x => x.Count);
            return await MapLayerProviderQueries.SitesAsync(_context, perSite);
        }

        public Task<List<int>> BranchesWithDataAsync() =>
            _context.SupervisionProjects.AsNoTracking().Where(p => p.SiteId != null).Select(p => p.BranchId).Distinct().ToListAsync();
    }
}
