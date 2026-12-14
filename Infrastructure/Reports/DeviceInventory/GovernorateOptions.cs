using Application.Common;
using Application.DTOs.Response.Reports;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.DeviceInventory
{
    internal static class GovernorateOptions
    {
        public const string Key = "governorate";

        public static ReportFilterDto Filter() =>
            Select(Key, "المحافظة", Governorates.All.OrderBy(g => g.NameAr).Select(g => new ReportOptionDto(g.Code, g.NameAr)));
    }
}
