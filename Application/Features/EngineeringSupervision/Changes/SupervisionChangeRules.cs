using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Changes
{
    /// <summary>
    /// حساب أمر التغيير وما يمنعه. بنود العقد بأسعارها نفسها، والحد من القيمة الأصلية لا من المعدَّلة، ويُقارَن به ما زاد عن الأصل
    /// وحده وما نقص عنه وحده بعد كل الأوامر. بند زاد في أمر ونقص في آخر يُحسب صافيه؛ وعقد بلا بنود لا صافي له فتُجمع زياداته ونواقصه.
    /// </summary>
    public static class SupervisionChangeRules
    {
        /// <summary>اقترب من الحد: بلغ أربعة أخماسه</summary>
        public const decimal NearPercent = 80m;

        public const string NoJustification = "ارفع الدراسة التبريرية أولاً: مرفق نوعه «الدراسة التبريرية لأمر التغيير»";

        /// <summary>عقد بقيمة إجمالية: يُكتب مبلغ تغييره بدل البنود</summary>
        public static bool IsLumpSum(SupervisionContract contract) => contract.Items.Count == 0;

        /// <summary>عقد مفسوخ لا يُغيَّر، لكن أيامه المبررة تدخل في حساب غرامته</summary>
        public static bool TakesOnlyJustifiedDays(SupervisionContractStatus status) => status == SupervisionContractStatus.Terminated;

        public static bool ChangesValue(SupervisionContractChange change) => change.Lines.Count > 0 || change.ValueChange != 0;

        /// <summary>يغيّر العقد نفسه: تلزمه دراسة تبريرية ثم ملحق عقد. والأيام المبررة وحدها لا تغيّره</summary>
        public static bool ChangesContract(SupervisionContractChange change) => change.ExtensionDays != 0 || ChangesValue(change);

        // ════════════════════ الحساب ════════════════════

        /// <summary>يملأ أرقام الأمر من عقده كما هو الآن (ببنوده، وقبل أثر هذا الأمر)</summary>
        public static void Measure(SupervisionContractChange change, SupervisionContract contract)
        {
            change.ValueBefore = contract.CurrentValue;
            change.DurationBefore = contract.CurrentDurationDays;
            if (IsLumpSum(contract))
            {
                change.IncreasesAfter = contract.ChangeIncreases + Math.Max(0, change.ValueChange);
                change.DecreasesAfter = contract.ChangeDecreases + Math.Max(0, -change.ValueChange);
                return;
            }

            var items = contract.Items.Where(i => i.Id != 0).ToDictionary(i => i.Id);
            Dictionary<int, decimal> changed = [];
            var (total, added) = (0m, 0m);
            foreach (var line in change.Lines)
            {
                if (line.IsNew)
                {
                    line.QuantityBefore = 0;
                    added += LineValue(line);
                }
                else
                {
                    var item = items[line.ContractItemId!.Value];
                    (line.QuantityBefore, line.UnitPrice) = (item.CurrentQuantity, item.UnitPrice);
                    changed[item.Id] = line.QuantityChange;
                }
                total += LineValue(line);
            }
            change.ValueChange = total;
            var (increases, decreases) = Net(contract.Items, changed);
            (change.IncreasesAfter, change.DecreasesAfter) = (increases + added, decreases);
        }

        /// <summary>أثر سطر على قيمة العقد: فرق قيمة البند قبله وبعده، فيبقى مجموع البنود مساوياً لقيمة العقد بلا كسور تقريب</summary>
        public static decimal LineValue(SupervisionContractChangeLine line) =>
            SupervisionRules.LineTotal(line.QuantityBefore + line.QuantityChange, line.UnitPrice) - SupervisionRules.LineTotal(line.QuantityBefore, line.UnitPrice);

        /// <summary>ما زادته البنود عن قيمتها الأصلية وما نقصته عنها</summary>
        /// <param name="changed">تغيير يُضاف إلى بنود بأرقامها قبل أن يُكتب عليها</param>
        public static (decimal Increases, decimal Decreases) Net(IEnumerable<SupervisionContractItem> items, IReadOnlyDictionary<int, decimal>? changed = null)
        {
            var (increases, decreases) = (0m, 0m);
            foreach (var item in items)
            {
                var quantity = item.CurrentQuantity + (changed?.GetValueOrDefault(item.Id) ?? 0);
                if (quantity == item.Quantity) continue;
                var difference = SupervisionRules.LineTotal(quantity, item.UnitPrice) - SupervisionRules.LineTotal(item.Quantity, item.UnitPrice);
                if (difference > 0) increases += difference;
                else decreases -= difference;
            }
            return (increases, decreases);
        }

        public static SupervisionChangeLimitDto Limit(decimal value, decimal percent, decimal increases, decimal decreases)
        {
            var limit = Math.Round(value * percent / 100m, 2, MidpointRounding.AwayFromZero);
            var most = Math.Max(increases, decreases);
            return new SupervisionChangeLimitDto
            {
                LimitPercent = percent,
                LimitValue = limit,
                Increases = increases,
                IncreasePercent = PercentOf(increases, value),
                Decreases = decreases,
                DecreasePercent = PercentOf(decreases, value),
                IsOver = most > limit,
                IsNear = most > 0 && most <= limit && most >= limit * NearPercent / 100m
            };
        }

        public static SupervisionChangeLimitDto Limit(SupervisionContract contract) =>
            Limit(contract.Value, contract.ChangeLimitPercent, contract.ChangeIncreases, contract.ChangeDecreases);

        /// <summary>العقود التي اقتربت من حدها أو تجاوزته، الأقرب إليه أولاً</summary>
        public static List<SupervisionContractLimitDto> NearLimit(IEnumerable<SupervisionChangeLimitRow> contracts) => contracts
            .Select(c => (Row: c, Limit: Limit(c.Value, c.LimitPercent, c.Increases, c.Decreases)))
            .Where(c => c.Limit.IsNear || c.Limit.IsOver)
            .OrderByDescending(c => c.Limit.LimitValue == 0 ? decimal.MaxValue : Math.Max(c.Limit.Increases, c.Limit.Decreases) / c.Limit.LimitValue).ThenBy(c => c.Row.ContractId)
            .Select(c => new SupervisionContractLimitDto
            {
                ContractId = c.Row.ContractId,
                ContractNumber = c.Row.Number,
                ContractTitle = c.Row.Title,
                ContractorName = c.Row.ContractorName,
                BranchId = c.Row.BranchId,
                ProjectId = c.Row.ProjectId,
                ProjectCode = c.Row.ProjectCode,
                ProjectName = c.Row.ProjectName,
                CurrencyName = SupervisionRules.Name(c.Row.Currency),
                Value = c.Row.Value,
                Limit = c.Limit,
                Notice = LimitNotice(c.Limit)!
            }).ToList();

        /// <summary>«زيادات أوامر التغيير 82% من قيمة العقد: اقتربت من حدها (25%)»؛ null = بعيدة عنه</summary>
        public static string? LimitNotice(SupervisionChangeLimitDto limit)
        {
            if (!limit.IsOver && !limit.IsNear) return null;
            var (what, percent) = limit.Increases >= limit.Decreases ? ("زيادات", limit.IncreasePercent) : ("نواقص", limit.DecreasePercent);
            return $"{what} أوامر التغيير {SupervisionChanges.Number(percent)}% من قيمة العقد: {(limit.IsOver ? "تجاوزت" : "اقتربت من")} حدها ({SupervisionChanges.Number(limit.LimitPercent)}%)";
        }

        /// <summary>المقارنة بالحد من المبالغ لا من النسبة المقرّبة</summary>
        private static decimal PercentOf(decimal amount, decimal value) =>
            value <= 0 ? 0 : Math.Round(amount / value * 100m, 2, MidpointRounding.AwayFromZero);

        // ════════════════════ ما يمنعه ════════════════════

        /// <summary>أمر لا يقبله عقده أياً كان ما يُرفق به: عند الحفظ، وثانية عند الإرسال والاعتماد (قد تغيّر العقد بينهما). بعد Measure</summary>
        public static string? FormProblem(SupervisionContractChange change, SupervisionContract contract)
        {
            if (TakesOnlyJustifiedDays(contract.Status) && ChangesContract(change))
                return $"العقد {SupervisionRules.Name(contract.Status)} — تُسجَّل له أيام مبررة وحدها، بلا بنود ولا تمديد";
            if (IsLumpSum(contract) && change.Lines.Count > 0)
                return "العقد بقيمة إجمالية بلا بنود — اكتب مبلغ التغيير بدل البنود";
            if (!ChangesContract(change) && change.JustifiedDays == 0)
                return "الأمر بلا أثر — أضف بنداً أو تمديداً أو أياماً مبررة";
            if (change.Lines.FirstOrDefault(l => l.QuantityBefore + l.QuantityChange < 0) is { } line)
                return $"البند «{line.ContractItem?.Code ?? line.Code}»: النقص أكبر من كميته الآن ({SupervisionChanges.Number(line.QuantityBefore)})";
            if (change.DurationBefore + change.ExtensionDays <= 0)
                return $"التقصير لا يُبقي من مدة العقد شيئاً ({SupervisionRules.DaysText(change.DurationBefore)})";
            if (change.ValueBefore + change.ValueChange < 0)
                return $"النقص أكبر من قيمة العقد الآن ({SupervisionChanges.Number(change.ValueBefore)})";
            return change.ValueBefore + change.ValueChange > SupervisionItemRules.MaxAmount
                ? "قيمة العقد بعد الأمر أكبر من الحد المسموح — راجع الكميات والأسعار" : null;
        }

        /// <summary>تجاوز الحد يلزمه قرار استثنائي معلل. وأمر لا يزيد ولا ينقص شيئاً لا يمنعه تجاوز سابق</summary>
        public static string? LimitProblem(SupervisionContractChange change, SupervisionContract contract)
        {
            if (!ChangesValue(change) || change.ExceptionalDecision != null) return null;
            var limit = Limit(contract.Value, contract.ChangeLimitPercent, change.IncreasesAfter, change.DecreasesAfter);
            if (!limit.IsOver) return null;
            var (what, amount, percent) = change.IncreasesAfter > limit.LimitValue
                ? ("زيادات", change.IncreasesAfter, limit.IncreasePercent) : ("نواقص", change.DecreasesAfter, limit.DecreasePercent);
            return $"{what} العقد مع هذا الأمر {SupervisionChanges.Number(amount)} ({SupervisionChanges.Number(percent)}%) أكبر من حد أوامر التغيير " +
                $"{SupervisionChanges.Number(limit.LimitPercent)}% ({SupervisionChanges.Number(limit.LimitValue)}) — خفّضها، أو اكتب القرار الاستثنائي وتعليله";
        }
    }
}
