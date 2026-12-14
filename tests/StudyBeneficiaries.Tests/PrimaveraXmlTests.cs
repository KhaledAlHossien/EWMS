using System.Text;
using Application.Features.CentralStudies.Schedules;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// قارئ تصدير XML من Primavera P6 (صيغة مخططات الفرع، مثل M500.xml): شجرة WBS، والمدد بالساعات، والحرج بالفائض، والنسب كسوراً
/// </summary>
public sealed class PrimaveraXmlTests
{
    [Fact]
    public void Reads_the_project_header()
    {
        var timeline = Parse(PrimaveraSample.Xml);

        Assert.Equal("Primavera P6", timeline.Format);
        Assert.Equal("مدرسة الأمل (S100)", timeline.Title);
        Assert.Equal(new DateTime(2027, 1, 3, 8, 0, 0), timeline.StartDate);
        Assert.Equal(new DateTime(2027, 1, 28, 17, 0, 0), timeline.FinishDate);
        Assert.Equal(new DateTime(2027, 1, 10, 8, 0, 0), timeline.StatusDate);   // DataDate
        Assert.Equal(PrimaveraSample.TaskCount, timeline.TaskCount);
        Assert.False(timeline.Truncated);
    }

    [Fact]
    public void Builds_the_wbs_tree_in_sequence_with_activities_under_their_node()
    {
        var timeline = Parse(PrimaveraSample.Xml);

        // نشاط بلا WBS معروف أولاً، ثم العقد برمزها (لا بـ SequenceNumber)، وأنشطة كل عقدة قبل عقدها الفرعية؛ العقدة الفارغة (104) لا تظهر
        Assert.Equal([1006, -103, 1000, 1001, -100, 1005, -101, 1002, 1003, -102, 1004], timeline.Tasks.Select(t => t.Uid));
        Assert.Equal(Enumerable.Range(1, 11), timeline.Tasks.Select(t => t.Id));
        Assert.Equal([1, 1, 2, 2, 1, 2, 2, 3, 3, 2, 3], timeline.Tasks.Select(t => t.OutlineLevel));
        // رمز العقدة برمز المشروع كما يعرضه P6
        Assert.Equal(["A001", "S100.0", "A100", "A110", "S100.1", "A900", "S100.1.1", "A200", "A210", "S100.1.2", "A300"], timeline.Tasks.Select(t => t.Wbs));
        Assert.Equal(4, timeline.Tasks.Count(t => t.IsSummary));
    }

    [Fact]
    public void Converts_hours_fractions_status_and_float()
    {
        var tasks = Parse(PrimaveraSample.Xml).Tasks.ToDictionary(t => t.Uid);

        var prep = tasks[1001];
        Assert.Equal("تجهيز الموقع", prep.Name);
        Assert.Equal(3, prep.DurationDays);            // 24 ساعة ÷ 8
        Assert.Equal(100, prep.PercentComplete);       // Completed
        Assert.False(prep.IsCritical);                 // المكتمل ليس حرجاً
        Assert.Equal(new DateTime(2027, 1, 3, 8, 0, 0), prep.ActualStart);
        Assert.Equal(new DateTime(2027, 1, 6, 17, 0, 0), prep.ActualFinish);

        var dig = tasks[1002];
        Assert.Equal(25, dig.PercentComplete);         // 0.25
        Assert.Equal(5, dig.DurationDays);
        Assert.True(dig.IsCritical);                   // نهاية متأخرة = نهاية مبكرة
        Assert.Null(dig.ActualFinish);

        Assert.False(tasks[1003].IsCritical);          // فائض 3 أيام
        Assert.Equal(0, tasks[1003].PercentComplete);

        var columns = tasks[1004];
        Assert.Equal(8, columns.DurationDays);         // 80 ساعة ÷ 10 (تقويم النشاط)
        Assert.True(columns.IsCritical);
        Assert.Equal("فريق الموقع", columns.Resources);
    }

    [Fact]
    public void Reads_milestones()
    {
        var tasks = Parse(PrimaveraSample.Xml).Tasks.ToDictionary(t => t.Uid);

        var handover = tasks[1000];
        Assert.True(handover.IsMilestone);
        Assert.Equal(0, handover.DurationDays);
        Assert.Equal(handover.Start, handover.Finish);

        var delivery = tasks[1005];                    // Finish Milestone بلا تاريخ بداية
        Assert.True(delivery.IsMilestone);
        Assert.Equal(new DateTime(2027, 1, 28, 17, 0, 0), delivery.Start);
        Assert.Equal(delivery.Start, delivery.Finish);
    }

    [Fact]
    public void Reads_links_with_their_type_and_lag_in_days()
    {
        var tasks = Parse(PrimaveraSample.Xml).Tasks.ToDictionary(t => t.Uid);

        var fs = Assert.Single(tasks[1002].Predecessors);
        Assert.Equal((1001, 1, 1m), (fs.Uid, fs.Type, fs.LagDays));      // Finish to Start، 8 ساعات

        var ss = Assert.Single(tasks[1003].Predecessors);
        Assert.Equal((1002, 3, 2m), (ss.Uid, ss.Type, ss.LagDays));      // Start to Start، 16 ساعة
        Assert.StartsWith("SS", ss.TypeName);

        // Finish to Finish، 4 ساعات بتقويم السابق (8 ساعات)؛ والارتباط بنشاط من مشروع آخر يُتجاهل
        var ff = Assert.Single(tasks[1004].Predecessors);
        Assert.Equal((1003, 0, 0.5m), (ff.Uid, ff.Type, ff.LagDays));
    }

    [Fact]
    public void Summaries_take_dates_progress_and_working_days_from_their_activities()
    {
        var tasks = Parse(PrimaveraSample.Xml).Tasks.ToDictionary(t => t.Uid);

        var prep = tasks[-103];
        Assert.Equal("التحضير", prep.Name);
        Assert.Equal(new DateTime(2027, 1, 3, 8, 0, 0), prep.Start);
        Assert.Equal(new DateTime(2027, 1, 6, 17, 0, 0), prep.Finish);
        Assert.Equal(100, prep.PercentComplete);
        Assert.Equal(3, prep.DurationDays);            // الأحد–الأربعاء بلا عطلة الثلاثاء 5/1
        Assert.Equal(new DateTime(2027, 1, 6, 17, 0, 0), prep.ActualFinish);

        var foundations = tasks[-101];
        Assert.Equal(16, foundations.PercentComplete); // (25×5 + 0×3) ÷ 8
        Assert.Equal(8, foundations.DurationDays);     // 9–17/1 بلا الجمعة
        Assert.True(foundations.IsCritical);
        Assert.Null(foundations.ActualFinish);

        var works = tasks[-100];                       // يشمل أنشطة عقده الفرعية
        Assert.Equal(new DateTime(2027, 1, 9, 8, 0, 0), works.Start);
        Assert.Equal(new DateTime(2027, 1, 28, 17, 0, 0), works.Finish);
        Assert.Equal(8, works.PercentComplete);        // 125 ÷ 16
        Assert.Equal(18, works.DurationDays);          // 9–28/1 بلا جمعتَي 15 و22
    }

    [Fact]
    public void Orders_nodes_and_activities_by_code_with_numbers_by_value()
    {
        // كمطبوعة P6 للمستخدم: A1310 قبل A1320 ولو بدأ بعده، وA900 قبل A1000، والعقدة 9 قبل 10 ولو سبقتها في SequenceNumber
        const string xml = """
            <APIBusinessObjects xmlns="http://xmlns.oracle.com/Primavera/P6Professional/V24.12/API/BusinessObjects">
              <Project>
                <Id>P</Id><Name>ترتيب</Name>
                <WBS><Code>10</Code><Name>عاشرة</Name><ObjectId>2</ObjectId><SequenceNumber>1</SequenceNumber></WBS>
                <WBS><Code>9</Code><Name>تاسعة</Name><ObjectId>1</ObjectId><SequenceNumber>2</SequenceNumber></WBS>
                <Activity><Id>A1320</Id><Name>ب</Name><ObjectId>11</ObjectId><StartDate>2027-02-09T08:00:00</StartDate><WBSObjectId>1</WBSObjectId></Activity>
                <Activity><Id>A1310</Id><Name>أ</Name><ObjectId>12</ObjectId><StartDate>2027-02-11T08:00:00</StartDate><WBSObjectId>1</WBSObjectId></Activity>
                <Activity><Id>A1000</Id><Name>د</Name><ObjectId>13</ObjectId><StartDate>2027-02-01T08:00:00</StartDate><WBSObjectId>2</WBSObjectId></Activity>
                <Activity><Id>a900</Id><Name>ج</Name><ObjectId>14</ObjectId><StartDate>2027-02-05T08:00:00</StartDate><WBSObjectId>2</WBSObjectId></Activity>
              </Project>
            </APIBusinessObjects>
            """;

        var timeline = Parse(xml);

        Assert.Equal(["P.9", "A1310", "A1320", "P.10", "a900", "A1000"], timeline.Tasks.Select(t => t.Wbs));
    }

    [Theory]
    [InlineData("""<APIBusinessObjects xmlns="http://xmlns.oracle.com/Primavera/P6Professional/V24.12/API/BusinessObjects"/>""")]
    [InlineData("""<APIBusinessObjects xmlns="http://xmlns.oracle.com/Primavera/P6Professional/V24.12/API/BusinessObjects"><Project><Name>x</Name></Project></APIBusinessObjects>""")]
    public void Rejects_an_export_without_activities(string content) =>
        Assert.Throws<InvalidOperationException>(() => Parse(content));

    private static Application.DTOs.Response.CentralStudies.StudyScheduleTimelineDto Parse(string xml)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        return ScheduleXml.Parse(stream);
    }
}
