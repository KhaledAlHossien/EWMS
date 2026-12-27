using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Findings;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Visits
{
    /// <summary>
    /// يطبّق قوائم نموذج النتائج على سجلات العقد: ملاحظات فُتحت في الزيارة، ومتابعات ملاحظات سابقة، وفحوص مرتبطة بها، ثم يفحص
    /// أن الترتيب الزمني معقول ويعيد حساب حالة الملاحظات. لا يحفظ شيئاً. وتقرير لجنة الجودة كشف مثلها بقوائمه نفسها.
    /// </summary>
    public sealed class SupervisionVisitResultsWriter
    {
        private readonly SupervisionDocument _document;
        private readonly List<SupervisionFinding> _findings;
        private readonly IReadOnlySet<int> _itemIds;
        private readonly DateTime _now;

        /// <param name="findings">كل ملاحظات العقد بمتابعاتها</param>
        /// <param name="itemIds">بنود العقد</param>
        public SupervisionVisitResultsWriter(SupervisionDocument document, IEnumerable<SupervisionFinding> findings, IReadOnlySet<int> itemIds, DateTime now)
        {
            _document = document;
            _findings = findings.ToList();
            _itemIds = itemIds;
            _now = now;
        }

        public List<SupervisionFinding> Added { get; } = [];
        public List<SupervisionFinding> Removed { get; } = [];

        private bool IsOwn(SupervisionFinding finding) => finding.OpenedInDocumentId == _document.Id;

        private static bool IsQuality(SupervisionDocument document) => document.Kind == SupervisionDocumentKind.QualityReport;

        /// <summary>«الزيارة P03-26-0004»، أو «تقرير الجودة PC0202-26-0001»</summary>
        private static string Label(SupervisionDocument document) => $"{(IsQuality(document) ? "تقرير الجودة" : "الزيارة")} {document.Number}";

        private string This => IsQuality(_document) ? "هذا التقرير" : "هذه الزيارة";

        /// <summary>ملاحظات الزيارة نفسها: يُعدَّل الموجود، ويُضاف الجديد بالمرجع التالي، ويُحذف ما غاب ما لم تتابعه زيارة أخرى</summary>
        /// <returns>الملاحظات بترتيب النموذج (لربط الفحوص بها)</returns>
        public List<SupervisionFinding> SaveFindings(IReadOnlyList<SupervisionVisitFindingFormDto> forms)
        {
            var own = _findings.Where(IsOwn).ToDictionary(f => f.Id);
            var next = _findings.Count == 0 ? 1 : _findings.Max(f => f.RefNumber) + 1;
            List<SupervisionFinding> saved = [];
            HashSet<int> seen = [];
            for (var n = 0; n < forms.Count; n++)
            {
                var (form, place) = (forms[n], $"الملاحظة {n + 1}");
                SupervisionFinding? finding;
                if (form.Id is int id and > 0)
                {
                    if (!own.TryGetValue(id, out finding) || !seen.Add(id))
                        throw new KeyNotFoundException($"{place}: غير موجودة في {This} — أعد تحميل الصفحة ثم أعد المحاولة");
                }
                else
                {
                    finding = new SupervisionFinding
                    {
                        ContractId = _document.ContractId!.Value,
                        OpenedInDocumentId = _document.Id,
                        OpenedIn = _document,
                        RefNumber = next++,
                        Status = SupervisionFindingStatus.Open,
                        CreatedAt = _now
                    };
                    Added.Add(finding);
                }
                finding.ContractItemId = Item(form.ContractItemId, place);
                finding.Description = form.Description.Trim();
                finding.Location = SupervisionRules.Clean(form.Location);
                finding.Priority = (SupervisionFindingPriority)form.Priority;
                finding.CorrectiveAction = SupervisionRules.Clean(form.CorrectiveAction);
                finding.ResponsibleParty = SupervisionRules.Clean(form.ResponsibleParty);
                finding.FirstDueDate = form.DueDate?.Date;
                saved.Add(finding);
            }

            foreach (var finding in own.Values.Where(f => !seen.Contains(f.Id)))
            {
                EnsureNotFollowed(finding);
                Removed.Add(finding);
            }
            _findings.RemoveAll(Removed.Contains);
            _findings.AddRange(Added);
            // فحص لم يُرسل في النموذج كان مرتبطاً بملاحظة حُذفت
            foreach (var check in _document.Visit!.Checks.Where(c => Removed.Any(r => r.Id == c.FindingId)))
                (check.FindingId, check.Finding) = (null, null);
            return saved;
        }

        public static void EnsureNotFollowed(SupervisionFinding finding)
        {
            if (finding.FollowUps.FirstOrDefault(f => f.DocumentId != finding.OpenedInDocumentId) is { } followUp)
                throw new InvalidOperationException($"الملاحظة {finding.RefNumber} تابعتها {Label(followUp.Document)} — لا تُحذف");
        }

        /// <summary>متابعة واحدة لكل ملاحظة سابقة في الزيارة؛ وما غاب عن القائمة تُرفع متابعته</summary>
        public void SaveFollowUps(IReadOnlyList<SupervisionVisitFollowUpFormDto> forms)
        {
            HashSet<int> seen = [];
            for (var n = 0; n < forms.Count; n++)
            {
                var (form, place) = (forms[n], $"المتابعة {n + 1}");
                var finding = _findings.FirstOrDefault(f => f.Id != 0 && f.Id == form.FindingId)
                    ?? throw new KeyNotFoundException($"{place}: الملاحظة غير موجودة على هذا العقد");
                if (IsOwn(finding)) throw new InvalidOperationException($"{place}: الملاحظة {finding.RefNumber} فُتحت في {This} — تُتابَع في زيارة لاحقة");
                if (!seen.Add(finding.Id)) throw new InvalidOperationException($"{place}: الملاحظة {finding.RefNumber} مكررة — تُتابَع مرة واحدة في {This}");

                var followUp = finding.FollowUps.FirstOrDefault(f => f.DocumentId == _document.Id);
                if (followUp == null)
                {
                    followUp = new SupervisionFindingFollowUp { DocumentId = _document.Id, Document = _document, CreatedAt = _now };
                    finding.FollowUps.Add(followUp);
                }
                followUp.Treatment = SupervisionRules.Clean(form.Treatment);
                followUp.Evidence = SupervisionRules.Clean(form.Evidence);
                followUp.Result = (SupervisionFollowUpResult)form.Result;
                followUp.DueDate = followUp.Result == SupervisionFollowUpResult.Continues ? form.DueDate?.Date : null;
                // رمز تزامن الملاحظة: زيارتان تتابعانها في اللحظة نفسها (إحداهما تغلقها) لا تمران معاً
                finding.UpdatedAt = _now;
            }
            foreach (var finding in _findings.Where(f => !seen.Contains(f.Id)))
                if (finding.FollowUps.RemoveAll(f => f.DocumentId == _document.Id) > 0) finding.UpdatedAt = _now;
        }

        /// <param name="saved">ما أعادته SaveFindings (null = لم تُرسل الملاحظات في النموذج)</param>
        public void SaveChecks(IReadOnlyList<SupervisionVisitCheckFormDto> forms, IReadOnlyList<SupervisionFinding>? saved)
        {
            var checks = _document.Visit!.Checks;
            checks.Clear();
            for (var n = 0; n < forms.Count; n++)
            {
                var (form, place) = (forms[n], $"الفحص {n + 1}");
                SupervisionFinding? finding = null;
                if (form.FindingIndex is int index)
                    finding = index >= 0 && index < saved?.Count ? saved[index]
                        : throw new InvalidOperationException($"{place}: الملاحظة المرتبطة به غير موجودة في النموذج");
                else if (form.FindingId is int id and > 0)
                    finding = _findings.FirstOrDefault(f => f.Id == id) ?? throw new KeyNotFoundException($"{place}: الملاحظة المرتبطة به غير موجودة على هذا العقد");
                checks.Add(new SupervisionVisitCheck
                {
                    SortOrder = n + 1,
                    ContractItemId = Item(form.ContractItemId, place),
                    Subject = form.Subject.Trim(),
                    Reference = SupervisionRules.Clean(form.Reference),
                    Result = (SupervisionCheckResult)form.Result,
                    Finding = finding
                });
            }
        }

        private int? Item(int? id, string place)
        {
            if (id is not > 0) return null;
            return _itemIds.Contains(id.Value) ? id : throw new KeyNotFoundException($"{place}: البند المختار ليس من بنود هذا العقد");
        }

        /// <summary>
        /// الترتيب الزمني بعد تثبيت تاريخ الزيارة: تُتابَع الملاحظة بعد فتحها، ولا تُغلق من زيارة أقدم من آخر متابعة لها، ولا تُتابَع بعد
        /// إغلاقها. زيارة قديمة تُدخل متأخرة تستطيع تسجيل «متابعة مطلوبة» لملاحظة أغلقتها زيارة بعدها.
        /// </summary>
        public void EnsureOrder()
        {
            var visitedAt = SupervisionFindingRules.VisitedAt(_document);
            foreach (var finding in _findings)
            {
                if (IsOwn(finding))
                {
                    if (finding.FollowUps.FirstOrDefault(f => SupervisionFindingRules.VisitedAt(f.Document) < visitedAt) is { } earlier)
                        throw new InvalidOperationException($"{Label(earlier.Document)} تابعت الملاحظة {finding.RefNumber} في {SupervisionFindingRules.VisitedAt(earlier.Document):yyyy/MM/dd HH:mm} — لا يكون تاريخ {This} بعدها");
                    continue;
                }
                var mine = finding.FollowUps.FirstOrDefault(f => f.DocumentId == _document.Id);
                if (mine == null) continue;
                if (SupervisionFindingRules.VisitedAt(finding.OpenedIn) > visitedAt)
                    throw new InvalidOperationException($"الملاحظة {finding.RefNumber} فُتحت في زيارة لاحقة ({SupervisionFindingRules.VisitedAt(finding.OpenedIn):yyyy/MM/dd}) — لا تُتابَع في كشف أقدم منها");
                var others = finding.FollowUps.Where(f => f != mine).ToList();
                if (others.FirstOrDefault(f => f.Result == SupervisionFollowUpResult.Closed) is { } closing
                    && SupervisionFindingRules.VisitedAt(closing.Document) <= visitedAt)
                    throw new InvalidOperationException($"الملاحظة {finding.RefNumber} أُغلقت في {Label(closing.Document)} — إن عادت المشكلة فافتح ملاحظة جديدة");
                if (mine.Result == SupervisionFollowUpResult.Closed && others.Any(f => SupervisionFindingRules.VisitedAt(f.Document) > visitedAt))
                    throw new InvalidOperationException($"الملاحظة {finding.RefNumber} تابعتها زيارة لاحقة — لا تُغلق من كشف أقدم منها");
            }
        }

        /// <summary>يعيد حساب ما تأثّر من ملاحظات العقد</summary>
        public void Refresh()
        {
            foreach (var finding in _findings) SupervisionFindingRules.Refresh(finding, _now);
        }

        /// <summary>ملخص لسجل النشاط</summary>
        public string Summary()
        {
            var mine = _findings.SelectMany(f => f.FollowUps.Where(u => u.DocumentId == _document.Id).Select(u => (f.RefNumber, u.Result))).ToList();
            string Refs(IEnumerable<int> refs) => string.Join("، ", refs.Order());
            List<string> lines = [];
            void Line(string label, List<int> refs)
            {
                if (refs.Count > 0) lines.Add($"{label}: {Refs(refs)}");
            }
            Line(IsQuality(_document) ? "ملاحظات التقرير" : "ملاحظات الزيارة", _findings.Where(IsOwn).Select(f => f.RefNumber).ToList());
            Line("أغلقت الملاحظات", mine.Where(m => m.Result == SupervisionFollowUpResult.Closed).Select(m => m.RefNumber).ToList());
            Line("متابعة مطلوبة", mine.Where(m => m.Result == SupervisionFollowUpResult.Continues).Select(m => m.RefNumber).ToList());
            if (_document.Visit!.Checks.Count(c => SupervisionVisitRules.IsNonConforming(c.Result)) is > 0 and var nonConforming)
                lines.Add($"فحوص غير مطابقة: {nonConforming}");
            return string.Join("\n", lines);
        }
    }
}
