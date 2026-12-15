using System.Text;
using Application.Features.CentralStudies.Schedules;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>قارئ XML من MS Project (MSPDI) لعرض الجدول الزمني لتنفيذ المشروع تفاعلياً، عبر ScheduleXml.Parse الذي يتعرّف الصيغة</summary>
public sealed class MsProjectXmlTests
{
    [Fact]
    public void Reads_tasks_outline_links_resources_and_baseline()
    {
        var timeline = Parse(MsProjectSample.Xml);

        Assert.Equal("MS Project", timeline.Format);
        Assert.Equal("تأهيل مدرسة الأمل", timeline.Title);
        Assert.Equal(new DateTime(2027, 1, 3, 8, 0, 0), timeline.StartDate);
        Assert.Equal(new DateTime(2027, 2, 4, 17, 0, 0), timeline.FinishDate);
        Assert.Equal(5, timeline.TaskCount);   // بلا المهمة الجامعة ولا السطر الفارغ ولا المهمة غير الفعّالة
        Assert.False(timeline.Truncated);
        Assert.Equal([1, 2, 3, 4, 6], timeline.Tasks.Select(t => t.Uid));

        var summary = timeline.Tasks[0];
        Assert.True(summary.IsSummary);
        Assert.Equal(1, summary.OutlineLevel);
        Assert.Equal("1", summary.Wbs);
        Assert.Equal(20, summary.DurationDays);

        var dig = timeline.Tasks[1];
        Assert.Equal(2, dig.OutlineLevel);
        Assert.True(dig.IsCritical);
        Assert.Equal(100, dig.PercentComplete);
        Assert.Equal(5, dig.DurationDays);
        Assert.Equal("فريق الإنشاء، مهندس الموقع", dig.Resources);
        Assert.Equal(new DateTime(2027, 1, 3, 8, 0, 0), dig.BaselineStart);
        Assert.Equal(new DateTime(2027, 1, 6, 17, 0, 0), dig.BaselineFinish);
        Assert.Equal(new DateTime(2027, 1, 3, 8, 0, 0), dig.ActualStart);

        var pour = timeline.Tasks[2];
        var link = Assert.Single(pour.Predecessors);
        Assert.Equal(2, link.Uid);
        Assert.Equal(1, link.Type);
        Assert.Equal(1, link.LagDays);   // 4800 عُشر دقيقة = 480 دقيقة = يوم عمل
        Assert.Null(pour.Resources);   // إسناد بلا مورد (-65535) لا يُعرض
        Assert.Equal("صب الأساسات بعد يوم من انتهاء الحفر", pour.Notes);

        var handover = timeline.Tasks[4];
        Assert.True(handover.IsMilestone);
        Assert.Equal(0, handover.DurationDays);
        Assert.Equal(3, Assert.Single(handover.Predecessors).Type);
    }

    [Fact]
    public void Title_falls_back_to_the_project_summary_task()
    {
        var xml = MsProjectSample.Xml.Replace("<Title>تأهيل مدرسة الأمل</Title>", string.Empty);
        Assert.Equal("المشروع الجامع", Parse(xml).Title);
    }

    [Theory]
    [InlineData("<Project><Tasks/></Project>")]                                       // بلا مساحة أسماء MS Project
    [InlineData("<APIBusinessObjects xmlns=\"http://example.com/other\"/>")]          // جذر P6 بمساحة أسماء أخرى
    [InlineData("<Workbook xmlns=\"http://schemas.microsoft.com/project\"/>")]
    [InlineData("<Project xmlns=\"http://schemas.microsoft.com/project\"><Tasks>")]  // ملف مبتور
    [InlineData("ليس XML")]
    [InlineData("<Project xmlns=\"http://schemas.microsoft.com/project\"><Tasks/></Project>")]   // بلا مهام
    public void Rejects_files_that_are_not_schedules(string content) =>
        Assert.Throws<InvalidOperationException>(() => Parse(content));

    [Fact]
    public void A_dtd_is_never_processed()
    {
        const string xml = """
            <?xml version="1.0"?>
            <!DOCTYPE Project [<!ENTITY x SYSTEM "file:///c:/windows/win.ini">]>
            <Project xmlns="http://schemas.microsoft.com/project"><Tasks><Task><UID>1</UID><ID>1</ID><Name>&x;</Name></Task></Tasks></Project>
            """;
        Assert.Throws<InvalidOperationException>(() => Parse(xml));
    }

    private static Application.DTOs.Response.CentralStudies.StudyScheduleTimelineDto Parse(string xml)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        return ScheduleXml.Parse(stream);
    }
}
