using System.Xml;
using System.Xml.Linq;
using Application.DTOs.Response.CentralStudies;
using static Application.Features.CentralStudies.Schedules.ScheduleXml;

namespace Application.Features.CentralStudies.Schedules
{
    /// <summary>
    /// قارئ تصدير XML من Primavera P6 (الجذر APIBusinessObjects، أي إصدار) — صيغة مخططات الفرع (مثال المستخدم M500.xml،
    /// P6 Professional 24.12، 2026-12-03). يُستدعى من ScheduleXml.Parse بعد التعرّف على الجذر، ويُقرأ أول مشروع في الملف:
    /// - عُقد WBS تصبح مهاماً ملخّصة بشجرتها، رمزها برمز المشروع كما يعرضه P6 (M500.1.1)، تواريخها وإنجازها من أنشطتها،
    ///   وعقدة بلا أنشطة لا تظهر. الترتيب كما في مطبوعة المستخدم من P6: العقد برمزها، والأنشطة تحت عقدتها برمزها (Activity ID)
    ///   — والأرقام داخل الرمز بقيمتها (A900 قبل A1000، و9 قبل 10) — لا بـ SequenceNumber ولا بالبداية.
    /// - رمز النشاط في عمود WBS؛ المعالم من نوعها (Start/Finish Milestone).
    /// - المدد والتأخير في P6 بالساعات، تُحوَّل إلى أيام بساعات يوم تقويم النشاط (8 إن لم يُذكر).
    /// - النشاط الحرج = الفائض الكلي (نهاية متأخرة − نهاية مبكرة) لا يتجاوز حدّ المشروع CriticalActivityFloatLimit؛ المكتمل غير حرج.
    /// - تاريخ الحالة = DataDate. لا خط أساس (P6 يصدّره مشروعاً منفصلاً، لم يُقرأ بعد).
    /// المعرّفات: النشاط بـ ObjectId، وعقدة WBS بسالبه كي لا يتصادما.
    /// </summary>
    public static class PrimaveraXml
    {
        private const string NamespacePrefix = "http://xmlns.oracle.com/Primavera/";
        private const decimal DefaultHoursPerDay = 8;

        internal static bool IsNamespace(string ns) => ns.StartsWith(NamespacePrefix, StringComparison.OrdinalIgnoreCase);

        private sealed record WbsNode(int Id, int? Parent, string? Code, string Name, int Sequence);
        private sealed record Link(int Predecessor, int Successor, int Type, decimal LagHours);
        private sealed record Calendar(decimal HoursPerDay, HashSet<DayOfWeek> DaysOff, HashSet<DateTime> Holidays);

        private sealed class Activity
        {
            public int Id;
            public string? Code, Name, Status, Type;
            public int? Wbs, Calendar;
            public DateTime? Start, Finish, ActualStart, ActualFinish, EarlyFinish, LateFinish;
            public decimal Percent, Hours;
        }

        private sealed class ProjectData
        {
            public string? Name, Code;
            public DateTime? DataDate, PlannedStart, ScheduledFinish, MustFinish;
            public int? RootWbs, DefaultCalendar;
            public decimal FloatLimitHours;
            public List<WbsNode> Wbs = [];
            public List<Activity> Activities = [];
            public List<Link> Links = [];
            public List<(int Activity, int Resource)> Assignments = [];
        }

        /// <summary>يقرأ من العنصر الجذر APIBusinessObjects (القارئ عليه)</summary>
        internal static StudyScheduleTimelineDto Read(XmlReader reader)
        {
            var calendars = new Dictionary<int, Calendar>();
            var resources = new Dictionary<int, string>();
            ProjectData? project = null;
            ReadChildren(reader, r =>
            {
                switch (r.LocalName)
                {
                    case "Calendar": AddCalendar(Element(r), calendars); break;
                    case "Resource":
                        var e = Element(r);
                        if (Int(e, "ObjectId") is int id && Text(e, "Name") is string n) resources[id] = n;
                        break;
                    case "Project":
                        if (project == null) project = ReadProject(r, calendars); else r.Skip();
                        break;
                    default: r.Skip(); break;
                }
            });
            if (project == null || project.Activities.Count == 0)
                throw new InvalidOperationException("ملف Primavera P6 لا يحوي أنشطة — صدّر المشروع مع أنشطته (File ← Export ← XML)");
            return Build(project, calendars, resources);
        }

        private static ProjectData ReadProject(XmlReader reader, Dictionary<int, Calendar> calendars)
        {
            var p = new ProjectData();
            ReadChildren(reader, r =>
            {
                switch (r.LocalName)
                {
                    case "WBS":
                        var w = Element(r);
                        if (Int(w, "ObjectId") is int wid)
                            p.Wbs.Add(new WbsNode(wid, Int(w, "ParentObjectId"), Text(w, "Code"), Text(w, "Name") ?? "(بلا اسم)", Int(w, "SequenceNumber") ?? 0));
                        break;
                    case "Activity":
                        if (ToActivity(Element(r)) is Activity a) p.Activities.Add(a);
                        break;
                    case "Relationship":
                        var l = Element(r);
                        if (Int(l, "PredecessorActivityObjectId") is int pred && Int(l, "SuccessorActivityObjectId") is int succ)
                            p.Links.Add(new Link(pred, succ, LinkType(Text(l, "Type")), Number(l, "Lag") ?? 0));
                        break;
                    case "ResourceAssignment":
                        var ra = Element(r);
                        if (Int(ra, "ActivityObjectId") is int act && Int(ra, "ResourceObjectId") is int res) p.Assignments.Add((act, res));
                        break;
                    case "Calendar": AddCalendar(Element(r), calendars); break;
                    case "Name": p.Name = Clean(r.ReadElementContentAsString()); break;
                    case "Id": p.Code = Clean(r.ReadElementContentAsString()); break;
                    case "DataDate": p.DataDate = Date(r.ReadElementContentAsString()); break;
                    case "PlannedStartDate": p.PlannedStart = Date(r.ReadElementContentAsString()); break;
                    case "ScheduledFinishDate": p.ScheduledFinish = Date(r.ReadElementContentAsString()); break;
                    case "MustFinishByDate": p.MustFinish = Date(r.ReadElementContentAsString()); break;
                    case "WBSObjectId": p.RootWbs = ToInt(r.ReadElementContentAsString()); break;
                    case "ActivityDefaultCalendarObjectId": p.DefaultCalendar = ToInt(r.ReadElementContentAsString()); break;
                    case "CriticalActivityFloatLimit": p.FloatLimitHours = Number(r.ReadElementContentAsString()) ?? 0; break;
                    default: r.Skip(); break;
                }
            });
            return p;
        }

        private static Activity? ToActivity(XElement e)
        {
            if (Int(e, "ObjectId") is not int id) return null;
            var percent = Number(e, "PercentComplete") ?? 0;
            return new Activity
            {
                Id = id,
                Code = Text(e, "Id"),
                Name = Text(e, "Name"),
                Status = Text(e, "Status"),
                Type = Text(e, "Type"),
                Wbs = Int(e, "WBSObjectId"),
                Calendar = Int(e, "CalendarObjectId"),
                Start = Date(Text(e, "StartDate")) ?? Date(Text(e, "PlannedStartDate")),
                Finish = Date(Text(e, "FinishDate")) ?? Date(Text(e, "PlannedFinishDate")),
                ActualStart = Date(Text(e, "ActualStartDate")),
                ActualFinish = Date(Text(e, "ActualFinishDate")),
                EarlyFinish = Date(Text(e, "RemainingEarlyFinishDate")),
                LateFinish = Date(Text(e, "RemainingLateFinishDate")),
                // P6 يكتب النسب كسوراً (0.25 = 25%)
                Percent = percent <= 1 ? percent * 100 : percent,
                Hours = Number(e, "AtCompletionDuration") ?? Number(e, "PlannedDuration") ?? 0
            };
        }

        private static StudyScheduleTimelineDto Build(ProjectData p, Dictionary<int, Calendar> calendars, Dictionary<int, string> resources)
        {
            var projectCalendar = p.DefaultCalendar is int dc && calendars.TryGetValue(dc, out var c0) ? c0 : calendars.Values.FirstOrDefault();
            decimal HoursPerDay(int? calendar) =>
                calendar is int id && calendars.TryGetValue(id, out var c) && c.HoursPerDay > 0 ? c.HoursPerDay
                : projectCalendar?.HoursPerDay > 0 ? projectCalendar.HoursPerDay : DefaultHoursPerDay;

            var byId = p.Activities.GroupBy(a => a.Id).ToDictionary(g => g.Key, g => g.First());
            var predecessors = p.Links
                .Where(l => byId.ContainsKey(l.Predecessor) && byId.ContainsKey(l.Successor))
                .ToLookup(l => l.Successor);
            var resourceNames = p.Assignments
                .Where(a => resources.ContainsKey(a.Resource))
                .GroupBy(a => a.Activity)
                .ToDictionary(g => g.Key, g => string.Join("، ", g.Select(a => resources[a.Resource]).Distinct()));

            StudyScheduleTaskDto ToTask(Activity a, int level)
            {
                var hoursPerDay = HoursPerDay(a.Calendar);
                var milestone = a.Type is "Start Milestone" or "Finish Milestone";
                var completed = a.Status == "Completed";
                DateTime? start = a.Start, finish = a.Finish;
                if (a.Type == "Start Milestone") finish = start ?? finish;
                if (a.Type == "Finish Milestone") start = finish ?? start;
                var critical = !completed && a.EarlyFinish is DateTime early && a.LateFinish is DateTime late
                    && (decimal)(late - early).TotalDays <= p.FloatLimitHours / hoursPerDay + 0.0001m;
                return new StudyScheduleTaskDto
                {
                    Uid = a.Id,
                    Name = a.Name ?? a.Code ?? "(بلا اسم)",
                    Wbs = a.Code,
                    OutlineLevel = level,
                    Start = start,
                    Finish = finish,
                    ActualStart = a.ActualStart,
                    ActualFinish = a.ActualFinish,
                    DurationDays = milestone ? 0 : Math.Round(a.Hours / hoursPerDay, 2),
                    PercentComplete = completed ? 100 : (int)Math.Round(Math.Clamp(a.Percent, 0, 100)),
                    IsMilestone = milestone,
                    IsCritical = critical,
                    Resources = resourceNames.GetValueOrDefault(a.Id),
                    Predecessors = predecessors[a.Id].Select(l => new StudySchedulePredecessorDto
                    {
                        Uid = l.Predecessor,
                        Type = l.Type,
                        TypeName = LinkName(l.Type),
                        LagDays = Math.Round(l.LagHours / HoursPerDay(byId[l.Predecessor].Calendar), 2)
                    }).ToList()
                };
            }

            // الشجرة: أبناء كل عقدة (والجذور = بلا أب معروف، أي تحت عقدة المشروع نفسه)
            var nodes = p.Wbs.GroupBy(w => w.Id).ToDictionary(g => g.Key, g => g.First());
            int? ParentOf(WbsNode w) => w.Parent is int parent && parent != w.Id && nodes.ContainsKey(parent) ? parent : null;
            var children = nodes.Values.ToLookup(ParentOf);
            var activitiesOf = p.Activities
                .ToLookup(a => a.Wbs is int w && nodes.ContainsKey(w) ? w : (int?)null);
            IEnumerable<WbsNode> Ordered(IEnumerable<WbsNode> list) =>
                list.OrderBy(w => w.Code, NaturalOrder.Instance).ThenBy(w => w.Sequence).ThenBy(w => w.Id);
            IEnumerable<Activity> InOrder(IEnumerable<Activity> list) =>
                list.OrderBy(a => a.Code, NaturalOrder.Instance).ThenBy(a => a.Start ?? DateTime.MaxValue).ThenBy(a => a.Id);

            var tasks = new List<StudyScheduleTaskDto>();
            var visited = new HashSet<int>();

            // يضيف عقدة WBS ثم أنشطتها ثم عقدها الفرعية؛ يعيد أنشطة شجرتها (لتلخيصها)، وعقدة بلا أنشطة تُحذف
            List<StudyScheduleTaskDto> Emit(WbsNode node, int level, string? parentCode)
            {
                if (!visited.Add(node.Id)) return [];   // دورة في الملف
                var code = parentCode == null ? node.Code : node.Code == null ? parentCode : $"{parentCode}.{node.Code}";
                var summary = new StudyScheduleTaskDto { Uid = -node.Id, Name = node.Name, Wbs = code, OutlineLevel = level, IsSummary = true };
                var at = tasks.Count;
                tasks.Add(summary);
                var leaves = new List<StudyScheduleTaskDto>();
                foreach (var a in InOrder(activitiesOf[node.Id]))
                {
                    var t = ToTask(a, level + 1);
                    tasks.Add(t);
                    leaves.Add(t);
                }
                foreach (var child in Ordered(children[node.Id])) leaves.AddRange(Emit(child, level + 1, code));
                if (leaves.Count == 0) { tasks.RemoveAt(at); return []; }
                Summarize(summary, leaves, projectCalendar);
                return leaves;
            }

            foreach (var a in InOrder(activitiesOf[null])) tasks.Add(ToTask(a, 1));
            foreach (var root in Ordered(children[null])) Emit(root, 1, p.Code);
            for (var i = 0; i < tasks.Count; i++) tasks[i].Id = i + 1;

            var result = new StudyScheduleTimelineDto
            {
                Format = Primavera,
                Title = p.Name == null ? p.Code : p.Code == null || p.Code == p.Name ? p.Name : $"{p.Name} ({p.Code})",
                StartDate = p.PlannedStart,
                FinishDate = p.ScheduledFinish ?? p.MustFinish,
                StatusDate = p.DataDate
            };
            return Complete(result, tasks);
        }

        /// <summary>تواريخ العقدة من أنشطتها، وإنجازها متوسطها موزوناً بالمدة، وحرجة إن كان فيها نشاط حرج، ومدتها أيام عمل تقويم المشروع</summary>
        private static void Summarize(StudyScheduleTaskDto summary, List<StudyScheduleTaskDto> leaves, Calendar? calendar)
        {
            summary.Start = leaves.Min(t => t.Start);
            summary.Finish = leaves.Max(t => t.Finish);
            summary.IsCritical = leaves.Any(t => t.IsCritical);
            var weight = leaves.Sum(t => t.DurationDays);
            summary.PercentComplete = weight > 0
                ? (int)Math.Round(leaves.Sum(t => t.PercentComplete * t.DurationDays) / weight)
                : (int)Math.Round(leaves.Average(t => (decimal)t.PercentComplete));
            summary.ActualStart = leaves.Min(t => t.ActualStart);
            summary.ActualFinish = leaves.All(t => t.ActualFinish != null) ? leaves.Max(t => t.ActualFinish) : null;
            summary.DurationDays = summary.Start is DateTime s && summary.Finish is DateTime f ? WorkingDays(s.Date, f.Date, calendar) : 0;
        }

        private static int WorkingDays(DateTime from, DateTime to, Calendar? calendar)
        {
            var days = 0;
            for (var d = from; d <= to && days < 100_000; d = d.AddDays(1))
                if (calendar == null || (!calendar.DaysOff.Contains(d.DayOfWeek) && !calendar.Holidays.Contains(d))) days++;
            return days;
        }

        /// <summary>تقويم P6: ساعات اليوم، وأيام الأسبوع بلا ساعات عمل، والعطل (استثناء بلا ساعات عمل)</summary>
        private static void AddCalendar(XElement e, Dictionary<int, Calendar> calendars)
        {
            if (Int(e, "ObjectId") is not int id) return;
            static bool NoWork(XElement day) =>
                !day.Descendants().Any(x => x.Name.LocalName == "WorkTime" && !string.IsNullOrWhiteSpace(Text(x, "Start")));
            var daysOff = e.Descendants().Where(x => x.Name.LocalName == "StandardWorkHours" && NoWork(x))
                .Select(x => Enum.TryParse<DayOfWeek>(Text(x, "DayOfWeek"), true, out var day) ? day : (DayOfWeek?)null)
                .OfType<DayOfWeek>().ToHashSet();
            var holidays = e.Descendants().Where(x => x.Name.LocalName == "HolidayOrException" && NoWork(x))
                .Select(x => Date(Text(x, "Date"))?.Date).OfType<DateTime>().ToHashSet();
            calendars[id] = new Calendar(Number(e, "HoursPerDay") ?? DefaultHoursPerDay, daysOff, holidays);
        }

        /// <summary>نوع الارتباط في P6 بنصّه، إلى أرقام MSPDI التي يفهمها العرض (0 FF، 1 FS، 2 SF، 3 SS)</summary>
        private static int LinkType(string? type) => type switch
        {
            "Finish to Finish" => 0,
            "Start to Finish" => 2,
            "Start to Start" => 3,
            _ => 1
        };

        private static int? ToInt(string? value) => int.TryParse(value, out var v) ? v : null;

        /// <summary>ترتيب الرموز كما يعرضها P6: الأرقام داخل الرمز بقيمتها (A900 قبل A1000، و2 قبل 10)، والحروف بلا فرق في حالتها؛ الفارغ أخيراً</summary>
        private sealed class NaturalOrder : IComparer<string?>
        {
            public static readonly NaturalOrder Instance = new();

            public int Compare(string? x, string? y)
            {
                if (x == null || y == null) return x == null ? (y == null ? 0 : 1) : -1;
                int i = 0, j = 0;
                while (i < x.Length && j < y.Length)
                {
                    int c;
                    if (char.IsAsciiDigit(x[i]) && char.IsAsciiDigit(y[j]))
                    {
                        int si = i, sj = j;
                        while (i < x.Length && char.IsAsciiDigit(x[i])) i++;
                        while (j < y.Length && char.IsAsciiDigit(y[j])) j++;
                        var a = x[si..i].TrimStart('0');
                        var b = y[sj..j].TrimStart('0');
                        c = a.Length != b.Length ? a.Length.CompareTo(b.Length) : string.CompareOrdinal(a, b);
                    }
                    else
                    {
                        c = char.ToUpperInvariant(x[i]).CompareTo(char.ToUpperInvariant(y[j]));
                        i++;
                        j++;
                    }
                    if (c != 0) return c;
                }
                var rest = (x.Length - i).CompareTo(y.Length - j);
                return rest != 0 ? rest : string.CompareOrdinal(x, y);
            }
        }
    }
}
