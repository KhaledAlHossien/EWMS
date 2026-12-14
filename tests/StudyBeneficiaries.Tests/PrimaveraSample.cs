namespace StudyBeneficiaries.Tests;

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
