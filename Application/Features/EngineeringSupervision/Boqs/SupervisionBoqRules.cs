using Application.Interfaces.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Boqs
{
    public static class SupervisionBoqRules
    {
        /// <summary>
        /// الكمية المتعاقد عليها من كل بند في نسخة من جدول الكميات، من عقود المشروع غير الملغاة ولا المفسوخة
        /// (إلا <paramref name="exceptContractId"/>). عقد على النسخة نفسها يُحسب ببنده؛ وعقد على نسخة أخرى يُحسب بكود البند
        /// ما دام الكود غير مكرر في هذه النسخة (المكرر لا يُعرف أيّ بنديه المقصود فلا يُنسب إلى أحدهما).
        /// </summary>
        public static Dictionary<int, decimal> Contracted(int boqId, IReadOnlyCollection<(int Id, string Code)> items,
            IEnumerable<SupervisionContractedRow> rows, int? exceptContractId = null)
        {
            var result = items.ToDictionary(i => i.Id, _ => 0m);
            var byCode = items.GroupBy(i => i.Code, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() == 1)
                .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);
            foreach (var row in rows.Where(r => r.ContractId != exceptContractId))
            {
                var itemId = row.BoqId == boqId ? row.BoqItemId : byCode.GetValueOrDefault(row.Code);
                if (result.ContainsKey(itemId)) result[itemId] += row.Quantity;
            }
            return result;
        }
    }
}
