using System.Globalization;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.Maintenance;

namespace Application.Features.EngineeringSupervision
{
    /// <summary>
    /// يعرف البند الذي يقصده سطر من ملف Excel (الكميات والكشوف وأسعار العروض): بمعرّفه في القالب، وإلا بكوده، وعند تكرار الكود بالوصف.
    /// </summary>
    public sealed class SupervisionItemMatcher
    {
        private readonly Dictionary<int, SupervisionContractItemDto> _byId;
        private readonly ILookup<string, SupervisionContractItemDto> _byCode;
        private readonly HashSet<int> _seen = [];
        private readonly string _source;

        /// <param name="source">ما تُطابَق معه البنود، في الرسائل</param>
        public SupervisionItemMatcher(IReadOnlyCollection<SupervisionContractItemDto> items, string source = "العقد")
        {
            _source = source;
            _byId = items.ToDictionary(i => i.Id);
            _byCode = items.ToLookup(i => i.Code, StringComparer.OrdinalIgnoreCase);
        }

        public IReadOnlySet<int> ItemIds => _byId.Keys.ToHashSet();

        /// <summary>البند، أو null مع الخطأ؛ وبند تكرر في الملف يُذكر مع خطئه</summary>
        public SupervisionContractItemDto? Match(string itemId, string code, string description, string unit, List<string> errors, List<string> warnings)
        {
            var item = Find(itemId.Trim(), code.Trim(), description, errors);
            if (item == null) return null;
            if (!_seen.Add(item.Id)) errors.Add("البند مكرر في الملف");
            if (unit.Length > 0 && MaintenanceClients.NormalizeName(unit) != MaintenanceClients.NormalizeName(item.Unit))
                warnings.Add($"الوحدة في الملف «{SupervisionItemRules.Short(unit, 30)}» ووحدة البند «{item.Unit}»");
            return item;
        }

        private SupervisionContractItemDto? Find(string itemId, string code, string description, List<string> errors)
        {
            if (itemId.Length > 0)
            {
                if (!int.TryParse(itemId, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || !_byId.TryGetValue(id, out var item))
                {
                    errors.Add("معرّف البند لا يخص هذا العقد — نزّل القالب من النظام");
                    return null;
                }
                // نسخ ولصق أزاح الأعمدة: الكود شاهد على أن السطر هو البند نفسه
                if (code.Length > 0 && !string.Equals(code, item.Code, StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add($"كود السطر «{SupervisionItemRules.Short(code, 50)}» غير كود البند الذي يشير إليه معرّفه «{item.Code}»");
                    return null;
                }
                return item;
            }
            if (code.Length == 0)
            {
                errors.Add("كود البند مطلوب");
                return null;
            }
            var same = _byCode[code].ToList();
            if (same.Count > 1)
            {
                var text = MaintenanceClients.NormalizeName(description);
                same = same.Where(i => MaintenanceClients.NormalizeName(i.Description) == text).ToList();
                if (same.Count != 1) errors.Add($"الكود مكرر في {_source} ولم يحسمه الوصف — نزّل القالب من النظام واملأه كما هو");
            }
            else if (same.Count == 0)
            {
                errors.Add($"البند غير موجود في {_source}");
            }
            return same.Count == 1 ? same[0] : null;
        }
    }
}
