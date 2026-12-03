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

    private static Application.DTOs.Response.StudyScheduleTimelineDto Parse(string xml)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        return ScheduleXml.Parse(stream);
    }
}

/// <summary>
/// تصدير P6 مصغّر بشكل M500.xml: تقويم عام 8 ساعات بلا الجمعة وعطلة 2027-01-05، وتقويم 10 ساعات، ومورد،
/// وعقد WBS (واحدة فارغة)، ونشاط بعقدة غير معروفة، ومعلمان، وأربعة ارتباطات أحدها من مشروع آخر.
/// </summary>
internal static class PrimaveraSample
{
    public const int TaskCount = 11;

    public const string Xml = """
        <?xml version="1.0" encoding="utf-8"?>
        <APIBusinessObjects xmlns="http://xmlns.oracle.com/Primavera/P6Professional/V24.12/API/BusinessObjects" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
          <Calendar>
            <HoursPerDay>8</HoursPerDay>
            <Name>6*8</Name>
            <ObjectId>10</ObjectId>
            <StandardWorkWeek>
              <StandardWorkHours><DayOfWeek>Sunday</DayOfWeek><WorkTime><Start>08:00:00</Start><Finish>16:59:00</Finish></WorkTime></StandardWorkHours>
              <StandardWorkHours><DayOfWeek>Monday</DayOfWeek><WorkTime><Start>08:00:00</Start><Finish>16:59:00</Finish></WorkTime></StandardWorkHours>
              <StandardWorkHours><DayOfWeek>Tuesday</DayOfWeek><WorkTime><Start>08:00:00</Start><Finish>16:59:00</Finish></WorkTime></StandardWorkHours>
              <StandardWorkHours><DayOfWeek>Wednesday</DayOfWeek><WorkTime><Start>08:00:00</Start><Finish>16:59:00</Finish></WorkTime></StandardWorkHours>
              <StandardWorkHours><DayOfWeek>Thursday</DayOfWeek><WorkTime><Start>08:00:00</Start><Finish>16:59:00</Finish></WorkTime></StandardWorkHours>
              <StandardWorkHours><DayOfWeek>Friday</DayOfWeek><WorkTime xsi:nil="true" /></StandardWorkHours>
              <StandardWorkHours><DayOfWeek>Saturday</DayOfWeek><WorkTime><Start>08:00:00</Start><Finish>16:59:00</Finish></WorkTime></StandardWorkHours>
            </StandardWorkWeek>
            <HolidayOrExceptions>
              <HolidayOrException><Date>2027-01-05T00:00:00</Date><WorkTime xsi:nil="true" /></HolidayOrException>
            </HolidayOrExceptions>
          </Calendar>
          <Calendar>
            <HoursPerDay>10</HoursPerDay>
            <Name>10h</Name>
            <ObjectId>20</ObjectId>
          </Calendar>
          <Resource>
            <Name>فريق الموقع</Name>
            <ObjectId>500</ObjectId>
          </Resource>
          <Project>
            <ActivityDefaultCalendarObjectId>10</ActivityDefaultCalendarObjectId>
            <CriticalActivityFloatLimit>0</CriticalActivityFloatLimit>
            <DataDate>2027-01-10T08:00:00</DataDate>
            <Id>S100</Id>
            <MustFinishByDate xsi:nil="true" />
            <Name>مدرسة الأمل</Name>
            <ObjectId>1</ObjectId>
            <PlannedStartDate>2027-01-03T08:00:00</PlannedStartDate>
            <ScheduledFinishDate>2027-01-28T17:00:00</ScheduledFinishDate>
            <WBS><Code>1</Code><Name>الأعمال الإنشائية</Name><ObjectId>100</ObjectId><ParentObjectId>1</ParentObjectId><SequenceNumber>200</SequenceNumber></WBS>
            <WBS><Code>1</Code><Name>الأساسات</Name><ObjectId>101</ObjectId><ParentObjectId>100</ParentObjectId><SequenceNumber>10</SequenceNumber></WBS>
            <WBS><Code>2</Code><Name>الهيكل</Name><ObjectId>102</ObjectId><ParentObjectId>100</ParentObjectId><SequenceNumber>20</SequenceNumber></WBS>
            <WBS><Code>0</Code><Name>التحضير</Name><ObjectId>103</ObjectId><ParentObjectId>1</ParentObjectId><SequenceNumber>300</SequenceNumber></WBS>
            <WBS><Code>3</Code><Name>فارغة</Name><ObjectId>104</ObjectId><ParentObjectId>100</ParentObjectId><SequenceNumber>30</SequenceNumber></WBS>
            <Activity>
              <ActualFinishDate>2027-01-03T08:00:00</ActualFinishDate><ActualStartDate>2027-01-03T08:00:00</ActualStartDate>
              <AtCompletionDuration>0</AtCompletionDuration><CalendarObjectId>10</CalendarObjectId>
              <FinishDate>2027-01-03T08:00:00</FinishDate><Id>A100</Id><Name>استلام الموقع</Name><ObjectId>1000</ObjectId>
              <PercentComplete>1</PercentComplete><StartDate>2027-01-03T08:00:00</StartDate><Status>Completed</Status>
              <Type>Start Milestone</Type><WBSObjectId>103</WBSObjectId>
            </Activity>
            <Activity>
              <ActualFinishDate>2027-01-06T17:00:00</ActualFinishDate><ActualStartDate>2027-01-03T08:00:00</ActualStartDate>
              <AtCompletionDuration>24</AtCompletionDuration><CalendarObjectId>10</CalendarObjectId>
              <FinishDate>2027-01-06T17:00:00</FinishDate><Id>A110</Id><Name>تجهيز الموقع</Name><ObjectId>1001</ObjectId>
              <PercentComplete>1</PercentComplete><StartDate>2027-01-03T08:00:00</StartDate><Status>Completed</Status>
              <Type>Task Dependent</Type><WBSObjectId>103</WBSObjectId>
            </Activity>
            <Activity>
              <ActualFinishDate xsi:nil="true" /><ActualStartDate>2027-01-09T08:00:00</ActualStartDate>
              <AtCompletionDuration>40</AtCompletionDuration><CalendarObjectId>10</CalendarObjectId>
              <FinishDate>2027-01-13T17:00:00</FinishDate><Id>A200</Id><Name>حفر الأساسات</Name><ObjectId>1002</ObjectId>
              <PercentComplete>0.25</PercentComplete>
              <RemainingEarlyFinishDate>2027-01-13T17:00:00</RemainingEarlyFinishDate><RemainingLateFinishDate>2027-01-13T17:00:00</RemainingLateFinishDate>
              <StartDate>2027-01-09T08:00:00</StartDate><Status>In Progress</Status><Type>Task Dependent</Type><WBSObjectId>101</WBSObjectId>
            </Activity>
            <Activity>
              <AtCompletionDuration>24</AtCompletionDuration><CalendarObjectId>10</CalendarObjectId>
              <FinishDate>2027-01-17T17:00:00</FinishDate><Id>A210</Id><Name>صب الأساسات</Name><ObjectId>1003</ObjectId>
              <PercentComplete>0</PercentComplete>
              <RemainingEarlyFinishDate>2027-01-17T17:00:00</RemainingEarlyFinishDate><RemainingLateFinishDate>2027-01-20T17:00:00</RemainingLateFinishDate>
              <StartDate>2027-01-14T08:00:00</StartDate><Status>Not Started</Status><Type>Task Dependent</Type><WBSObjectId>101</WBSObjectId>
            </Activity>
            <Activity>
              <AtCompletionDuration>80</AtCompletionDuration><CalendarObjectId>20</CalendarObjectId>
              <FinishDate>2027-01-26T17:00:00</FinishDate><Id>A300</Id><Name>الأعمدة</Name><ObjectId>1004</ObjectId>
              <PercentComplete>0</PercentComplete>
              <RemainingEarlyFinishDate>2027-01-26T17:00:00</RemainingEarlyFinishDate><RemainingLateFinishDate>2027-01-26T17:00:00</RemainingLateFinishDate>
              <StartDate>2027-01-18T08:00:00</StartDate><Status>Not Started</Status><Type>Task Dependent</Type><WBSObjectId>102</WBSObjectId>
            </Activity>
            <Activity>
              <AtCompletionDuration>0</AtCompletionDuration><CalendarObjectId>10</CalendarObjectId>
              <FinishDate>2027-01-28T17:00:00</FinishDate><Id>A900</Id><Name>تسليم المشروع</Name><ObjectId>1005</ObjectId>
              <PercentComplete>0</PercentComplete><PlannedStartDate xsi:nil="true" /><StartDate xsi:nil="true" /><Status>Not Started</Status>
              <Type>Finish Milestone</Type><WBSObjectId>100</WBSObjectId>
            </Activity>
            <Activity>
              <AtCompletionDuration>8</AtCompletionDuration>
              <FinishDate>2027-01-02T17:00:00</FinishDate><Id>A001</Id><Name>نشاط بلا WBS</Name><ObjectId>1006</ObjectId>
              <PercentComplete>0</PercentComplete><StartDate>2027-01-02T08:00:00</StartDate><Status>Not Started</Status>
              <Type>Task Dependent</Type><WBSObjectId>7777</WBSObjectId>
            </Activity>
            <Relationship><Lag>8</Lag><PredecessorActivityObjectId>1001</PredecessorActivityObjectId><SuccessorActivityObjectId>1002</SuccessorActivityObjectId><Type>Finish to Start</Type></Relationship>
            <Relationship><Lag>16</Lag><PredecessorActivityObjectId>1002</PredecessorActivityObjectId><SuccessorActivityObjectId>1003</SuccessorActivityObjectId><Type>Start to Start</Type></Relationship>
            <Relationship><Lag>4</Lag><PredecessorActivityObjectId>1003</PredecessorActivityObjectId><SuccessorActivityObjectId>1004</SuccessorActivityObjectId><Type>Finish to Finish</Type></Relationship>
            <Relationship><Lag>0</Lag><PredecessorActivityObjectId>9999</PredecessorActivityObjectId><SuccessorActivityObjectId>1004</SuccessorActivityObjectId><Type>Finish to Start</Type></Relationship>
            <ResourceAssignment><ActivityObjectId>1004</ActivityObjectId><ResourceObjectId>500</ResourceObjectId></ResourceAssignment>
          </Project>
        </APIBusinessObjects>
        """;
}
