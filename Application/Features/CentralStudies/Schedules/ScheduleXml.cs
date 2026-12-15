using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Application.DTOs.Response.CentralStudies;

namespace Application.Features.CentralStudies.Schedules
{
    /// <summary>
    /// قارئ ملف XML للجدول الزمني لتنفيذ المشروع (للعرض التفاعلي): يتعرّف الصيغة من العنصر الجذر ثم يسلّمه لقارئها —
    /// Primavera P6 (تصدير XML: APIBusinessObjects، وهي صيغة مخططات الفرع) أو MS Project (MSPDI: حفظ باسم ← XML).
    /// يُقرأ تدفقاً، وDTD ممنوع (لا كيانات خارجية ولا تضخيم كيانات)، ولا يُحلّ أي مرجع خارجي.
    /// فيه أيضاً ما يشترك فيه القارئان.
    /// </summary>
    public static class ScheduleXml
    {
        /// <summary>أقصى مهام يعيدها العرض التفاعلي (رسم أكثر منها يثقل الصفحة)؛ ما زاد يُذكر عدده ويُقطع</summary>
        public const int MaxTasks = 10_000;
        internal const int MaxNotesLength = 1000;

        public const string MsProject = "MS Project";
        public const string Primavera = "Primavera P6";

        /// <summary>
        /// يقرأ الملف ويعيد المخطط. ملف ليس XML صالحاً، أو ليس من Primavera P6 أو MS Project، أو بلا مهام = InvalidOperationException برسالة عربية.
        /// </summary>
        public static StudyScheduleTimelineDto Parse(Stream content)
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true,
                IgnoreWhitespace = true,
                CloseInput = false
            };
            try
            {
                using var reader = XmlReader.Create(content, settings);
                if (reader.MoveToContent() == XmlNodeType.Element)
                {
                    if (reader.LocalName == "APIBusinessObjects" && PrimaveraXml.IsNamespace(reader.NamespaceURI))
                        return PrimaveraXml.Read(reader);
                    if (reader.LocalName == "Project" && reader.NamespaceURI == MsProjectXml.Namespace)
                        return MsProjectXml.Read(reader);
                }
                throw new InvalidOperationException(
                    "الملف ليس جدولاً زمنياً بصيغة XML — صدّره من Primavera P6 (File ← Export ← XML) أو من MS Project (حفظ باسم ← XML)");
            }
            catch (XmlException)
            {
                throw new InvalidOperationException("ملف XML غير صالح (بنيته تالفة) — صدّر الجدول من جديد بصيغة XML");
            }
        }

        /// <summary>يُكمل المخطط: العدد، والقطع بعد MaxTasks، وبداية المشروع ونهايته من المهام إن لم يذكرهما الملف</summary>
        internal static StudyScheduleTimelineDto Complete(StudyScheduleTimelineDto result, List<StudyScheduleTaskDto> tasks)
        {
            result.TaskCount = tasks.Count;
            result.Truncated = tasks.Count > MaxTasks;
            result.Tasks = result.Truncated ? tasks.Take(MaxTasks).ToList() : tasks;
            result.StartDate ??= tasks.Min(t => t.Start);
            result.FinishDate ??= tasks.Max(t => t.Finish);
            return result;
        }

        /// <summary>
        /// يمرّ على العناصر المباشرة للعنصر الحالي واحداً واحداً. على المعالِج أن يستهلك العنصر الذي يُسلَّم إليه كاملاً
        /// (Element أو ReadElementContentAsString أو Skip)، ثم يُتجاوز ما بقي حتى نهاية الأب.
        /// </summary>
        internal static void ReadChildren(XmlReader reader, Action<XmlReader> each)
        {
            if (reader.IsEmptyElement) { reader.Read(); return; }
            var depth = reader.Depth;
            reader.Read();
            while (!reader.EOF && reader.Depth > depth)
            {
                if (reader.NodeType == XmlNodeType.Element && reader.Depth == depth + 1) each(reader);
                else if (reader.NodeType == XmlNodeType.Element) reader.Skip();
                else reader.Read();
            }
            if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth) reader.Read();
        }

        /// <summary>نوع الارتباط كما في MSPDI: 0 نهاية-نهاية، 1 نهاية-بداية، 2 بداية-نهاية، 3 بداية-بداية</summary>
        public static string LinkName(int type) => type switch
        {
            0 => "FF نهاية ← نهاية",
            2 => "SF بداية ← نهاية",
            3 => "SS بداية ← بداية",
            _ => "FS نهاية ← بداية"
        };

        internal static XElement Element(XmlReader reader) => (XElement)XNode.ReadFrom(reader);

        internal static string? Text(XElement e, string local)
        {
            var x = e.Elements().FirstOrDefault(c => c.Name.LocalName == local);
            return x == null ? null : Clean(x.Value);
        }

        internal static int? Int(XElement e, string local) =>
            int.TryParse(Text(e, local), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;

        internal static decimal? Number(XElement e, string local) => Number(Text(e, local));

        internal static decimal? Number(string? value) =>
            decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;

        internal static bool Bool(XElement e, string local) => Text(e, local) is "1" or "true";

        internal static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        internal static string? Notes(string? notes) =>
            notes == null ? null : notes.Length > MaxNotesLength ? notes[..MaxNotesLength] + "…" : notes;

        /// <summary>تواريخ الصيغتين محلية بلا منطقة زمنية (2026-01-05T08:00:00)؛ تبقى كما هي</summary>
        internal static DateTime? Date(string? value) =>
            DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? DateTime.SpecifyKind(d, DateTimeKind.Unspecified) : null;
    }
}
