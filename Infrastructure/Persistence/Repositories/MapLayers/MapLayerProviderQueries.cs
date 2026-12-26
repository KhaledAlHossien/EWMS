using Application.Common;
using Application.DTOs.Response.MapLayers;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.MapLayers
{
    /// <summary>ما تتشاركه مزوّدات طبقات الخريطة: قيم الفلتر الرقمية، والمواقع بعدد سجلات كل منها</summary>
    internal static class MapLayerProviderQueries
    {
        public static List<int> Ints(IReadOnlyDictionary<string, List<string>> filter, string key) =>
            filter.TryGetValue(key, out var values) ? values.Select(v => int.TryParse(v, out var n) ? n : 0).Where(n => n > 0).ToList() : [];

        /// <param name="counts">رقم الموقع ← عدد السجلات فيه</param>
        public static async Task<List<MapSiteDto>> SitesAsync(DataContext context, IReadOnlyDictionary<int, int> counts)
        {
            var siteIds = counts.Keys.ToList();
            var sites = await context.Sites.AsNoTracking()
                .Where(s => siteIds.Contains(s.Id))
                .OrderBy(s => s.Name)
                .Select(s => new MapSiteDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    Description = s.Description,
                    GovernorateCode = s.GovernorateCode,
                    Latitude = s.Latitude,
                    Longitude = s.Longitude
                }).ToListAsync();
            foreach (var site in sites)
            {
                site.GovernorateName = Governorates.NameOf(site.GovernorateCode);
                site.Count = counts[site.Id];
            }
            return sites;
        }
    }
}
