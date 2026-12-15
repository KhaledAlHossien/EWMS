using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Application.DTOs.Response.CentralStudies;
using static Application.Features.CentralStudies.Schedules.ScheduleXml;

namespace Application.Features.CentralStudies.Schedules
{
    /// <summary>
    /// قارئ ملف XML من MS Project (صيغة MSPDI: ملف ← حفظ باسم ← XML، وتصدّره أيضاً ProjectLibre وغيره). يُستدعى من ScheduleXml.Parse
    /// بعد التعرّف على الجذر. كل مهمة أو مورد أو إسناد يُحمَّل وحده، فلا يُبنى الملف كاملاً في الذاكرة.
    /// </summary>
    public static class MsProjectXml
    {
        public const string Namespace = "http://schemas.microsoft.com/project";
        /// <summary>دقائق يوم العمل الافتراضية في MS Project حين لا يذكرها الملف</summary>
        private const int DefaultMinutesPerDay = 480;

        /// <summary>يقرأ من العنصر الجذر Project (القارئ عليه)</summary>
        internal static StudyScheduleTimelineDto Read(XmlReader reader)
        {
            var result = new StudyScheduleTimelineDto { Format = MsProject };
            var minutesPerDay = DefaultMinutesPerDay;
            string? name = null, title = null, rootTaskName = null;
            var raw = new List<XElement>();
            var resources = new Dictionary<int, string>();
            var assignments = new List<(int Task, int Resource)>();

            // عناصر المشروع المباشرة، والمجموعات (Tasks/Resources/Assignments) بعناصرها كلٌّ على حدة
            ReadChildren(reader, r =>
            {
                switch (r.LocalName)
                {
                    case "Tasks": ReadChildren(r, t => { if (t.LocalName == "Task") raw.Add(Element(t)); else t.Skip(); }); break;
                    case "Resources":
                        ReadChildren(r, x =>
                        {
                            if (x.LocalName != "Resource") { x.Skip(); return; }
                            var e = Element(x);
                            if (!Bool(e, "IsNull") && Int(e, "UID") is int uid && Text(e, "Name") is string n) resources[uid] = n;
                        });
                        break;
                    case "Assignments":
                        ReadChildren(r, x =>
                        {
                            if (x.LocalName != "Assignment") { x.Skip(); return; }
                            var e = Element(x);
                            if (Int(e, "TaskUID") is int t && Int(e, "ResourceUID") is int res && res >= 0) assignments.Add((t, res));
                        });
                        break;
                    case "Name": name = Clean(r.ReadElementContentAsString()); break;
                    case "Title": title = Clean(r.ReadElementContentAsString()); break;
                    case "StartDate": result.StartDate = Date(r.ReadElementContentAsString()); break;
                    case "FinishDate": result.FinishDate = Date(r.ReadElementContentAsString()); break;
                    case "StatusDate": result.StatusDate = Date(r.ReadElementContentAsString()); break;
                    case "MinutesPerDay":
                        if (int.TryParse(r.ReadElementContentAsString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var m) && m > 0)
                            minutesPerDay = m;
                        break;
                    default: r.Skip(); break;
                }
            });

            var names = assignments
                .Where(a => resources.ContainsKey(a.Resource))
                .GroupBy(a => a.Task)
                .ToDictionary(g => g.Key, g => string.Join("، ", g.Select(a => resources[a.Resource]).Distinct()));

            var tasks = new List<StudyScheduleTaskDto>();
            foreach (var e in raw)
            {
                // سطر فارغ في MS Project، ومهمة المشروع الجامعة (UID 0 / المستوى 0) — اسمها عنوان احتياطي
                if (Bool(e, "IsNull")) continue;
                var uid = Int(e, "UID");
                var level = Int(e, "OutlineLevel") ?? 1;
                if (uid is null) continue;
                if (uid == 0 || level == 0) { rootTaskName ??= Text(e, "Name"); continue; }
                if (e.Elements().Any(x => x.Name.LocalName == "Active") && !Bool(e, "Active")) continue;
                tasks.Add(ToTask(e, uid.Value, level, minutesPerDay, names));
            }
            if (tasks.Count == 0)
                throw new InvalidOperationException("ملف MS Project لا يحوي مهاماً — أضف مهام الجدول ثم صدّره من جديد");

            result.Title = title ?? rootTaskName ?? name;
            return Complete(result, tasks.OrderBy(t => t.Id).ThenBy(t => t.Uid).ToList());
        }

        private static StudyScheduleTaskDto ToTask(XElement e, int uid, int level, int minutesPerDay, Dictionary<int, string> resources)
        {
            var baseline = e.Elements().Where(x => x.Name.LocalName == "Baseline")
                .FirstOrDefault(b => (Int(b, "Number") ?? 0) == 0);
            return new StudyScheduleTaskDto
            {
                Uid = uid,
                Id = Int(e, "ID") ?? uid,
                Name = Text(e, "Name") ?? "(بلا اسم)",
                Wbs = Text(e, "WBS") ?? Text(e, "OutlineNumber"),
                OutlineLevel = Math.Max(1, level),
                Start = Date(Text(e, "Start")),
                Finish = Date(Text(e, "Finish")),
                ActualStart = Date(Text(e, "ActualStart")),
                ActualFinish = Date(Text(e, "ActualFinish")),
                BaselineStart = baseline == null ? null : Date(Text(baseline, "Start")),
                BaselineFinish = baseline == null ? null : Date(Text(baseline, "Finish")),
                DurationDays = Days(Text(e, "Duration"), minutesPerDay),
                PercentComplete = Math.Clamp(Int(e, "PercentComplete") ?? 0, 0, 100),
                IsSummary = Bool(e, "Summary"),
                IsMilestone = Bool(e, "Milestone"),
                IsCritical = Bool(e, "Critical"),
                Resources = resources.GetValueOrDefault(uid),
                Notes = Notes(Text(e, "Notes")),
                Predecessors = e.Elements().Where(x => x.Name.LocalName == "PredecessorLink")
                    .Select(p => (Uid: Int(p, "PredecessorUID"), Type: Int(p, "Type") ?? 1, Lag: Int(p, "LinkLag") ?? 0))
                    .Where(p => p.Uid is int id && id > 0)
                    .Select(p => new StudySchedulePredecessorDto
                    {
                        Uid = p.Uid!.Value,
                        Type = p.Type is >= 0 and <= 3 ? p.Type : 1,
                        TypeName = LinkName(p.Type),
                        // LinkLag بأعشار الدقيقة
                        LagDays = Math.Round(p.Lag / 10m / minutesPerDay, 2)
                    })
                    .ToList()
            };
        }

        /// <summary>المدة بصيغة ISO 8601 (PT40H0M0S = 40 ساعة عمل) بأيام العمل حسب دقائق يوم المشروع</summary>
        private static decimal Days(string? duration, int minutesPerDay)
        {
            if (string.IsNullOrEmpty(duration)) return 0;
            try
            {
                return Math.Round((decimal)XmlConvert.ToTimeSpan(duration).TotalMinutes / minutesPerDay, 2);
            }
            catch (FormatException)
            {
                return 0;
            }
        }
    }
}
