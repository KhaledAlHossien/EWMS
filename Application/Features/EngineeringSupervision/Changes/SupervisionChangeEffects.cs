using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Changes
{
    /// <summary>
    /// أثر اعتماد أمر التغيير على عقده والتراجع عنه: كميات بنوده وبنوده الجديدة، ومجموع قيمه وأيامه، وما بلغه من الحد. القيمة
    /// والمدة والكميات الأصلية لا تُمس.
    /// </summary>
    public class SupervisionChangeEffects
    {
        private readonly ISupervisionChangeService _service;
        private readonly ISupervisionContractService _contracts;
        private readonly SupervisionChangeMeter _meter;

        public SupervisionChangeEffects(ISupervisionChangeService service, ISupervisionContractService contracts, SupervisionChangeMeter meter)
        {
            _service = service;
            _contracts = contracts;
            _meter = meter;
        }

        public async Task ApplyAsync(SupervisionDocument document, DateTime now)
        {
            var (contract, change) = (await _meter.MeasureAsync(document), document.Change!);
            change.Sequence = await _service.GetLastSequenceAsync(contract.Id) + 1;
            var last = contract.Items.Select(i => i.SortOrder).DefaultIfEmpty(0).Max();
            foreach (var line in change.Lines.OrderBy(l => l.SortOrder).ToList())
            {
                if (!line.IsNew)
                {
                    line.ContractItem!.QuantityChange += line.QuantityChange;
                    continue;
                }
                line.ContractItem = new SupervisionContractItem
                {
                    BoqItemId = line.BoqItemId,
                    SortOrder = ++last,
                    Code = line.Code!,
                    Description = line.Description!,
                    Unit = line.Unit!,
                    QuantityChange = line.QuantityChange,
                    UnitPrice = line.UnitPrice
                };
                contract.Items.Add(line.ContractItem);
            }
            Shift(contract, change, 1, now);
            document.EffectiveDate = now.Date;
        }

        /// <summary>آخر أمر معتمد وحده (يفحصه المعالج)، فما قبله يعود كما كان</summary>
        public async Task UndoAsync(SupervisionDocument document, DateTime now)
        {
            var (contract, change) = (await _meter.MeasureAsync(document), document.Change!);
            var added = change.Lines.Where(l => l.IsNew && l.ContractItem != null).ToList();
            if (added.Count > 0)
            {
                var used = await _contracts.GetUsedItemIdsAsync(contract.Id, exceptChangeId: change.DocumentId);
                var codes = added.Where(l => used.Contains(l.ContractItemId!.Value)).Select(l => l.Code).ToList();
                if (codes.Count > 0)
                    throw new InvalidOperationException($"بنود أضافها هذا الأمر مذكورة في وثائق أخرى للعقد (زيارات أو محاضر حصر أو أوامر تغيير): {string.Join("، ", codes.Take(5))} — احذفها من تلك الوثائق أولاً");
            }
            foreach (var line in change.Lines)
            {
                if (!line.IsNew)
                {
                    line.ContractItem!.QuantityChange -= line.QuantityChange;
                    continue;
                }
                contract.Items.Remove(line.ContractItem!);
                (line.ContractItem, line.ContractItemId) = (null, null);
            }
            Shift(contract, change, -1, now);
            change.Sequence = null;
            document.EffectiveDate = null;
        }

        private static void Shift(SupervisionContract contract, SupervisionContractChange change, int sign, DateTime now)
        {
            contract.ChangesValue += sign * change.ValueChange;
            contract.ExtensionDays += sign * change.ExtensionDays;
            contract.JustifiedDays += sign * change.JustifiedDays;
            if (SupervisionChangeRules.IsLumpSum(contract))
            {
                contract.ChangeIncreases += sign * Math.Max(0, change.ValueChange);
                contract.ChangeDecreases += sign * Math.Max(0, -change.ValueChange);
            }
            else
            {
                (contract.ChangeIncreases, contract.ChangeDecreases) = SupervisionChangeRules.Net(contract.Items);
            }

            // تنبيهات المدة التي لم تعد في موعدها بعد التمديد تُرسل من جديد حين يحل
            if (contract.CommencementDate is not DateTime commencement || (change.ExtensionDays == 0 && change.JustifiedDays == 0)) return;
            var level = Math.Min(contract.TimeAlertPercent ?? 0, SupervisionRules.TimeAlert(commencement, contract.CurrentDurationDays, now));
            contract.TimeAlertPercent = level == 0 ? null : level;
        }
    }
}
