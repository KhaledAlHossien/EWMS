namespace StudyBeneficiaries.Tests;

/// <summary>مخطط صغير بصيغة MS Project «XML Format» (MSPDI) كما يصدّره MS Project</summary>
internal static class MsProjectSample
{
    public const string Xml = """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Project xmlns="http://schemas.microsoft.com/project">
          <SaveVersion>14</SaveVersion>
          <Name>مخطط.xml</Name>
          <Title>تأهيل مدرسة الأمل</Title>
          <StartDate>2027-01-03T08:00:00</StartDate>
          <FinishDate>2027-02-04T17:00:00</FinishDate>
          <MinutesPerDay>480</MinutesPerDay>
          <Calendars><Calendar><UID>1</UID><Name>Standard</Name></Calendar></Calendars>
          <Tasks>
            <Task><UID>0</UID><ID>0</ID><Name>المشروع الجامع</Name><OutlineLevel>0</OutlineLevel><Summary>1</Summary></Task>
            <Task>
              <UID>1</UID><ID>1</ID><Name>الأعمال الإنشائية</Name><WBS>1</WBS><OutlineNumber>1</OutlineNumber><OutlineLevel>1</OutlineLevel>
              <Start>2027-01-03T08:00:00</Start><Finish>2027-01-28T17:00:00</Finish><Duration>PT160H0M0S</Duration>
              <PercentComplete>40</PercentComplete><Summary>1</Summary><Milestone>0</Milestone><Critical>1</Critical>
            </Task>
            <Task>
              <UID>2</UID><ID>2</ID><Name>الحفر</Name><WBS>1.1</WBS><OutlineLevel>2</OutlineLevel>
              <Start>2027-01-03T08:00:00</Start><Finish>2027-01-07T17:00:00</Finish><Duration>PT40H0M0S</Duration>
              <ActualStart>2027-01-03T08:00:00</ActualStart><ActualFinish>2027-01-07T17:00:00</ActualFinish>
              <PercentComplete>100</PercentComplete><Summary>0</Summary><Critical>1</Critical><Active>1</Active>
              <Baseline><Number>0</Number><Start>2027-01-03T08:00:00</Start><Finish>2027-01-06T17:00:00</Finish></Baseline>
              <Baseline><Number>1</Number><Start>2026-12-01T08:00:00</Start><Finish>2026-12-02T17:00:00</Finish></Baseline>
            </Task>
            <Task>
              <UID>3</UID><ID>3</ID><Name>صب الأساسات</Name><WBS>1.2</WBS><OutlineLevel>2</OutlineLevel>
              <Start>2027-01-09T08:00:00</Start><Finish>2027-01-28T17:00:00</Finish><Duration>PT120H0M0S</Duration>
              <PercentComplete>20</PercentComplete><Notes>صب الأساسات بعد يوم من انتهاء الحفر</Notes>
              <PredecessorLink><PredecessorUID>2</PredecessorUID><Type>1</Type><CrossProject>0</CrossProject><LinkLag>4800</LinkLag><LagFormat>7</LagFormat></PredecessorLink>
            </Task>
            <Task>
              <UID>5</UID><ID>4</ID><Name>مهمة ملغاة</Name><OutlineLevel>1</OutlineLevel><Active>0</Active>
              <Start>2027-01-10T08:00:00</Start><Finish>2027-01-10T17:00:00</Finish>
            </Task>
            <Task>
              <UID>4</UID><ID>5</ID><Name>الأعمال المعمارية</Name><WBS>2</WBS><OutlineLevel>1</OutlineLevel>
              <Start>2027-01-29T08:00:00</Start><Finish>2027-02-04T17:00:00</Finish><Duration>PT40H0M0S</Duration>
              <PredecessorLink><PredecessorUID>3</PredecessorUID><Type>1</Type></PredecessorLink>
            </Task>
            <Task><UID>7</UID><ID>6</ID><IsNull>1</IsNull></Task>
            <Task>
              <UID>6</UID><ID>7</ID><Name>التسليم الأولي</Name><WBS>3</WBS><OutlineLevel>1</OutlineLevel>
              <Start>2027-02-04T17:00:00</Start><Finish>2027-02-04T17:00:00</Finish><Duration>PT0H0M0S</Duration><Milestone>1</Milestone>
              <PredecessorLink><PredecessorUID>4</PredecessorUID><Type>3</Type></PredecessorLink>
            </Task>
          </Tasks>
          <Resources>
            <Resource><UID>0</UID><ID>0</ID><IsNull>0</IsNull></Resource>
            <Resource><UID>1</UID><ID>1</ID><Name>فريق الإنشاء</Name></Resource>
            <Resource><UID>2</UID><ID>2</ID><Name>مهندس الموقع</Name></Resource>
          </Resources>
          <Assignments>
            <Assignment><UID>1</UID><TaskUID>2</TaskUID><ResourceUID>1</ResourceUID></Assignment>
            <Assignment><UID>2</UID><TaskUID>2</TaskUID><ResourceUID>2</ResourceUID></Assignment>
            <Assignment><UID>3</UID><TaskUID>3</TaskUID><ResourceUID>-65535</ResourceUID></Assignment>
          </Assignments>
        </Project>
        """;
}
