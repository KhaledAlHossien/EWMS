using Application.DTOs.Request.SystemSettings;
using Application.Features.SystemSettings.WelcomeMessages;
using Application.Features.SystemSettings.WelcomeMessages.Commands.Delete;
using Application.Features.SystemSettings.WelcomeMessages.Commands.Update;
using Application.Features.SystemSettings.Workday;
using Application.Features.SystemSettings.Workday.Queries.MyDay;
using Application.Features.SystemSettings.Workday.Settings;
using Application.Features.SystemSettings.Workday.Settings.Commands.Update;
using Application.Interfaces.Identity;
using Domain.Entities.AssignedTasks;
using Domain.Entities.Identity;
using Domain.Entities.SystemSettings;
using Domain.Entities.Vacations;
using Domain.Enums.AssignedTasks;
using Domain.Enums.SystemSettings;
using Domain.Enums.Vacations;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories.Identity;
using Infrastructure.Persistence.Repositories.SystemSettings;
using Infrastructure.Persistence.Repositories.Vacations;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// رسائل الدوام ومواقيت الصلاة (طلب الواجهة 2026-12-05): توسيع الرسائل الترحيبية، إعدادات الدوام (رابطة العالم الإسلامي
/// أو أم القرى — شرط المستخدم)، و«يومي».
/// </summary>
public sealed class WorkdayMessagesTests : IDisposable
{
    private const int Me = 5;
    private const int Other = 6;
    private readonly DataContext _db = new(new DbContextOptionsBuilder<DataContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString(), o => o.EnableNullChecks(false)).Options);

    // السبت 2026-12-05، الأحد 2026-12-06، الخميس 2026-12-03، الجمعة 2026-12-04
    private static readonly DateTime Thursday = new(2026, 12, 3);
    private static readonly DateTime Saturday = new(2026, 12, 5);
    private static readonly DateTime Sunday = new(2026, 12, 6);
    private static readonly DateTime Monday = new(2026, 12, 7);

    public WorkdayMessagesTests()
    {
        _db.Roles.Add(new Role { Id = 1, Name = "موظف" });
        _db.Users.AddRange(
            new User { Id = Me, RoleId = 1, FullName = "سامر علي", Email = "me@test.invalid", PasswordHash = "x", IsActive = true },
            new User { Id = Other, RoleId = 1, FullName = "آخر", Email = "o@test.invalid", PasswordHash = "x", IsActive = true });
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    // ─────────── التقويم ───────────

    [Fact]
    public void Day_bits_follow_the_spec_Sunday_1_to_Saturday_64()
    {
        Assert.Equal(1, WorkdayCalendar.DayBit(DayOfWeek.Sunday));
        Assert.Equal(16, WorkdayCalendar.DayBit(DayOfWeek.Thursday));
        Assert.Equal(32, WorkdayCalendar.DayBit(DayOfWeek.Friday));
        Assert.Equal(64, WorkdayCalendar.DayBit(DayOfWeek.Saturday));
        Assert.True(WorkdayCalendar.HasDay(WorkdaySettings.Defaults().WorkDays, DayOfWeek.Thursday));
        Assert.False(WorkdayCalendar.HasDay(WorkdaySettings.Defaults().WorkDays, DayOfWeek.Friday));
        Assert.True(WorkdayCalendar.MessageMatchesDay(0, DayOfWeek.Saturday));
        Assert.False(WorkdayCalendar.MessageMatchesDay(16, DayOfWeek.Sunday));
    }

    [Fact]
    public void Ramadan_needs_the_setting_and_both_dates()
    {
        var s = WorkdaySettings.Defaults();
        Assert.False(WorkdayCalendar.IsRamadan(s, Sunday));                     // بلا تواريخ
        s.RamadanStart = new DateOnly(2026, 12, 1);
        s.RamadanEnd = new DateOnly(2026, 12, 6);
        Assert.True(WorkdayCalendar.IsRamadan(s, Sunday));                      // آخر يوم شامل
        Assert.False(WorkdayCalendar.IsRamadan(s, Monday));
        s.RamadanEnabled = false;
        Assert.False(WorkdayCalendar.IsRamadan(s, Sunday));
    }

    [Fact]
    public void Work_days_skip_the_weekend_and_public_holidays()
    {
        var s = WorkdaySettings.Defaults();
        var holidays = new List<PublicHoliday> { new() { Name = "عطلة", StartDate = Sunday, EndDate = Sunday } };
        Assert.False(WorkdayCalendar.IsWorkDay(s, Sunday, holidays));
        Assert.Equal(Thursday, WorkdayCalendar.LastWorkDayBefore(s, Monday, holidays));
        Assert.Equal(Monday, WorkdayCalendar.NextWorkDayAfter(s, Thursday, holidays));
    }

    [Fact]
    public void Only_the_two_methods_the_user_chose_exist_and_default_is_MWL()
    {
        Assert.Equal(PrayerCalcMethod.MuslimWorldLeague, WorkdaySettings.Defaults().CalcMethod);
        Assert.Equal(new[] { 2, 4 }, Enum.GetValues<PrayerCalcMethod>().Select(m => (int)m).ToArray());
        var mwl = WorkdayCalendar.MethodInfo(PrayerCalcMethod.MuslimWorldLeague);
        Assert.Equal(("رابطة العالم الإسلامي", 18.0, (double?)17.0, (int?)null), (mwl.Name, mwl.FajrAngle, mwl.IshaAngle, mwl.IshaMinutesAfterMaghrib));
        var uaq = WorkdayCalendar.MethodInfo(PrayerCalcMethod.UmmAlQura);
        Assert.Equal(("جامعة أم القرى", 18.5, (double?)null, (int?)90, (int?)120),
            (uaq.Name, uaq.FajrAngle, uaq.IshaAngle, uaq.IshaMinutesAfterMaghrib, uaq.IshaMinutesAfterMaghribInRamadan));
    }

    // ─────────── التحقق ───────────

    private static WorkdaySettingsRequestDto ValidSettings()
    {
        var d = WorkdaySettings.Defaults();
        var dto = new WorkdaySettingsRequestDto();
        foreach (var p in typeof(WorkdaySettingsRequestDto).GetProperties())
            p.SetValue(dto, typeof(WorkdaySettings).GetProperty(p.Name)!.GetValue(d));
        return dto;
    }

    [Fact]
    public void Default_settings_are_valid_and_each_rule_rejects_its_bad_value()
    {
        var v = new WorkdaySettingsRequestDtoValidator();
        Assert.True(v.Validate(ValidSettings()).IsValid);

        void Rejects(Action<WorkdaySettingsRequestDto> change)
        {
            var dto = ValidSettings();
            change(dto);
            var result = v.Validate(dto);
            Assert.False(result.IsValid);
            Assert.All(result.Errors, e => Assert.Matches("[؀-ۿ]", e.ErrorMessage));
        }

        Rejects(d => d.WorkEnd = d.WorkStart);
        Rejects(d => d.WorkDays = 0);
        Rejects(d => d.WorkDays = 128);
        Rejects(d => d.CalcMethod = (PrayerCalcMethod)1);                       // الأوقاف/المصرية/كراتشي غير معروضة
        Rejects(d => d.CalcMethod = (PrayerCalcMethod)3);
        Rejects(d => d.AsrMethod = (AsrJuristicMethod)3);
        Rejects(d => d.Latitude = 91);
        Rejects(d => d.Longitude = -181);
        Rejects(d => d.UtcOffsetMinutes = 900);
        Rejects(d => d.IshaAdjust = 31);
        Rejects(d => d.FajrAdjust = -31);
        Rejects(d => d.DhuhrIqamaMinutes = 61);
        Rejects(d => d.PrayerReminderMinutes = -1);
        Rejects(d => d.HealthReminderEveryMinutes = 20);
        Rejects(d => d.City = " ");
        Rejects(d => d.RamadanStart = new DateOnly(2027, 2, 8));                // البداية دون النهاية
        Rejects(d => { d.RamadanStart = new DateOnly(2027, 3, 9); d.RamadanEnd = new DateOnly(2027, 2, 8); });
        Rejects(d => { d.RamadanWorkStart = new TimeOnly(14, 0); d.RamadanWorkEnd = new TimeOnly(9, 0); });

        var uaq = ValidSettings();
        uaq.CalcMethod = PrayerCalcMethod.UmmAlQura;
        uaq.RamadanStart = new DateOnly(2027, 2, 8);
        uaq.RamadanEnd = new DateOnly(2027, 3, 9);
        Assert.True(v.Validate(uaq).IsValid);
    }

    [Fact]
    public void An_old_UI_body_without_the_new_fields_is_valid()
    {
        var v = new WelcomeMessageRequestDtoValidator();
        Assert.True(v.Validate(new WelcomeMessageRequestDto { Message = "مرحباً" }).IsValid);
        Assert.False(v.Validate(new WelcomeMessageRequestDto { Message = "x", Period = (WorkdayPeriod)11 }).IsValid);
        Assert.False(v.Validate(new WelcomeMessageRequestDto { Message = "x", DaysOfWeek = 128 }).IsValid);
        Assert.False(v.Validate(new WelcomeMessageRequestDto { Message = "x", Source = new string('م', 151) }).IsValid);
        Assert.False(v.Validate(new WelcomeMessageRequestDto { Message = "x", Season = (MessageSeason)3 }).IsValid);
    }

    // ─────────── الرسائل ───────────

    private WelcomeMessage AddMessage(WorkdayPeriod period, int days = 0, MessageSeason season = MessageSeason.Any, bool active = true, bool system = false)
    {
        var m = new WelcomeMessage
        {
            Title = "يا {الاسم}",
            Message = "نص {الاسم}",
            IsActive = active,
            Period = period,
            Category = WelcomeMessageCategory.Greeting,
            DaysOfWeek = days,
            Season = season,
            IsSystem = system,
            CreatedAt = DateTime.UtcNow
        };
        _db.WelcomeMessages.Add(m);
        _db.SaveChanges();
        return m;
    }

    [Fact]
    public async Task Today_library_filters_by_day_mask_season_and_activity()
    {
        var any = AddMessage(WorkdayPeriod.WorkStart);
        var sundayOnly = AddMessage(WorkdayPeriod.WorkStart, days: 1);
        AddMessage(WorkdayPeriod.WorkEnd, days: 16);                            // الخميس فقط
        var ramadan = AddMessage(WorkdayPeriod.Midday, season: MessageSeason.Ramadan);
        var notRamadan = AddMessage(WorkdayPeriod.Midday, season: MessageSeason.NotRamadan);
        AddMessage(WorkdayPeriod.Morning, active: false);
        var service = new WelcomeMessageService(_db);

        var sunday = (await service.GetActiveForDayAsync(DayOfWeek.Sunday, isRamadan: false)).Select(m => m.Id).ToList();
        Assert.Equal(new[] { any.Id, sundayOnly.Id, notRamadan.Id }.OrderBy(i => i), sunday.OrderBy(i => i));

        var sundayRamadan = (await service.GetActiveForDayAsync(DayOfWeek.Sunday, isRamadan: true)).Select(m => m.Id).ToList();
        Assert.Contains(ramadan.Id, sundayRamadan);
        Assert.DoesNotContain(notRamadan.Id, sundayRamadan);

        var dto = WelcomeMessageSupport.ForToday(any, " سامر علي ");
        Assert.Equal(("يا سامر علي", "نص سامر علي"), (dto.Title, dto.Message));
    }

    [Fact]
    public async Task Login_message_comes_only_from_the_Login_period()
    {
        AddMessage(WorkdayPeriod.WorkStart);
        AddMessage(WorkdayPeriod.Friday);
        var service = new WelcomeMessageService(_db);
        Assert.Null(await service.GetRandomActiveAsync(DayOfWeek.Sunday, false));

        var login = AddMessage(WorkdayPeriod.Login, days: 1);
        Assert.Equal(login.Id, (await service.GetRandomActiveAsync(DayOfWeek.Sunday, false))!.Id);
        Assert.Null(await service.GetRandomActiveAsync(DayOfWeek.Monday, false));
    }

    [Fact]
    public async Task A_system_message_can_be_disabled_but_not_deleted()
    {
        var m = AddMessage(WorkdayPeriod.WorkStart, days: 16, season: MessageSeason.Ramadan, system: true);
        var service = new WelcomeMessageService(_db);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new DeleteWelcomeMessageCommandHandler(service).Handle(new DeleteWelcomeMessageCommand(m.Id), default));
        Assert.Equal(WelcomeMessageSupport.SystemMessageDelete, ex.Message);

        // واجهة قديمة لا ترسل الحقول الجديدة: يتغير النص والتفعيل ويبقى التصنيف
        var dto = await new UpdateWelcomeMessageCommandHandler(service)
            .Handle(new UpdateWelcomeMessageCommand(m.Id, new WelcomeMessageRequestDto { Message = "معدّلة", IsActive = false }), default);
        Assert.Equal((WorkdayPeriod.WorkStart, 16, MessageSeason.Ramadan, true, false, "معدّلة"),
            (dto.Period, dto.DaysOfWeek, dto.Season, dto.IsSystem, dto.IsActive, dto.Message));

        var own = AddMessage(WorkdayPeriod.Login);
        await new DeleteWelcomeMessageCommandHandler(service).Handle(new DeleteWelcomeMessageCommand(own.Id), default);
        Assert.False(_db.WelcomeMessages.Any(x => x.Id == own.Id));
    }

    [Fact]
    public void A_new_message_without_the_new_fields_is_a_Login_greeting_for_every_day()
    {
        var m = new WelcomeMessage();
        WelcomeMessageSupport.Apply(m, new WelcomeMessageRequestDto { Message = " أهلاً ", Source = "  " }, isNew: true);
        Assert.Equal((WorkdayPeriod.Login, WelcomeMessageCategory.Greeting, 0, MessageSeason.Any, (string?)null, "أهلاً", false),
            (m.Period, m.Category, m.DaysOfWeek, m.Season, m.Source, m.Message, m.IsSystem));
    }

    // ─────────── الإعدادات ───────────

    [Fact]
    public async Task Settings_update_creates_the_row_and_records_who_changed_it()
    {
        var settings = new WorkdaySettingsService(_db);
        Assert.Equal("دمشق", (await settings.GetAsync()).City);                   // بلا صف = الافتراضي

        var dto = ValidSettings();
        dto.CalcMethod = PrayerCalcMethod.UmmAlQura;
        dto.IshaAdjust = 3;
        var result = await new UpdateWorkdaySettingsCommandHandler(settings, Users(), new FakeCurrentUser(_db, Me))
            .Handle(new UpdateWorkdaySettingsCommand(dto), default);

        Assert.Equal((PrayerCalcMethod.UmmAlQura, "جامعة أم القرى", 90, "سامر علي", 3),
            (result.CalcMethod, result.CalcMethodName, result.CalcMethodParams.IshaMinutesAfterMaghrib, result.UpdatedByName, result.IshaAdjust));
        var row = _db.WorkdaySettings.AsNoTracking().Single();
        Assert.Equal((1, PrayerCalcMethod.UmmAlQura, Me), (row.Id, row.CalcMethod, row.UpdatedByUserId));
    }

    // ─────────── «يومي» ───────────

    private GetMyDayQueryHandler MyDay() => new(new WorkdaySettingsService(_db), new PublicHolidayService(_db), new WorkdayService(_db), new FakeCurrentUser(_db, Me));

    private void AddVacation(int userId, DateTime end, VacationStatus status = VacationStatus.Approved, int days = 3)
    {
        if (!_db.VacationType.Any()) _db.VacationType.Add(new VacationType { Id = 1, Name = "إجازة سنوية" });
        _db.Vacation.Add(new Vacation
        {
            UserId = userId,
            VacationTypeId = 1,
            DepartmentId = 1,
            BranchId = 1,
            Status = status,
            VacDayCount = days,
            StartVac = end.AddDays(-days),
            EndVac = end,
            Segments = { new VacationSegment { StartDate = end.AddDays(-days), EndDate = end, Days = days } }
        });
        _db.SaveChanges();
    }

    [Fact]
    public async Task Returned_from_vacation_shows_on_the_first_work_day_only()
    {
        AddVacation(Me, Thursday);
        AddVacation(Other, Thursday);
        AddVacation(Me, Thursday.AddDays(-7), VacationStatus.Rejected);

        var sunday = await MyDay().BuildAsync(Sunday.AddHours(9));
        Assert.True(sunday.IsWorkDay);
        Assert.Equal(("إجازة سنوية", new DateOnly(2026, 12, 3), 3),
            (sunday.ReturnedFromVacation!.VacationType, sunday.ReturnedFromVacation.EndDate, sunday.ReturnedFromVacation.Days));

        Assert.Null((await MyDay().BuildAsync(Monday.AddHours(9))).ReturnedFromVacation);
        var saturday = await MyDay().BuildAsync(Saturday.AddHours(9));
        Assert.False(saturday.IsWorkDay);
        Assert.Null(saturday.ReturnedFromVacation);
    }

    [Fact]
    public async Task A_vacation_ending_on_the_weekend_is_still_welcomed_on_Sunday()
    {
        AddVacation(Me, Saturday);
        Assert.NotNull((await MyDay().BuildAsync(Sunday.AddHours(9))).ReturnedFromVacation);
    }

    [Fact]
    public async Task Holiday_today_and_the_next_holiday_within_30_days()
    {
        _db.PublicHolidays.AddRange(
            new PublicHoliday { Name = "عطلة اليوم", StartDate = Sunday, EndDate = Monday },
            new PublicHoliday { Name = "القادمة", StartDate = Sunday.AddDays(12), EndDate = Sunday.AddDays(13) },
            new PublicHoliday { Name = "بعيدة", StartDate = Sunday.AddDays(40), EndDate = Sunday.AddDays(40) });
        _db.SaveChanges();

        var day = await MyDay().BuildAsync(Sunday.AddHours(9));
        Assert.False(day.IsWorkDay);
        Assert.Equal(("عطلة اليوم", new DateOnly(2026, 12, 7)), (day.Holiday!.Name, day.Holiday.EndDate));
        Assert.Equal(("القادمة", 12), (day.NextHoliday!.Name, day.NextHoliday.DaysLeft));

        Assert.Equal(20, (await MyDay().BuildAsync(Sunday.AddDays(20))).NextHoliday!.DaysLeft);   // «بعيدة» صارت خلال 30 يوماً
        Assert.Null((await MyDay().BuildAsync(Sunday.AddDays(41))).NextHoliday);
    }

    [Fact]
    public async Task Task_counts_cover_only_my_own_assigned_tasks()
    {
        var thursday9 = Thursday.AddHours(9);
        var nextWorkDay = Sunday;                                               // بعد الخميس: الأحد
        void Task(int? assignee, AssignedTaskStatus status, DateTime? due = null, DateTime? completedLocal = null) =>
            _db.AssignedTasks.Add(new AssignedTask
            {
                Title = "م",
                AssigneeUserId = assignee,
                Status = status,
                DueDate = due,
                CompletedAt = completedLocal == null ? null : DateTime.SpecifyKind(completedLocal.Value, DateTimeKind.Local).ToUniversalTime()
            });

        Task(Me, AssignedTaskStatus.Done, completedLocal: Thursday.AddHours(10));
        Task(Me, AssignedTaskStatus.Done, completedLocal: Thursday.AddHours(-1));          // أمس محلياً
        Task(Me, AssignedTaskStatus.InReview);
        Task(Me, AssignedTaskStatus.Todo, due: nextWorkDay);
        Task(Me, AssignedTaskStatus.InProgress, due: Thursday.AddDays(-2));
        Task(Me, AssignedTaskStatus.Todo, due: Thursday.AddDays(1));                       // الجمعة: ليست يوم العمل القادم
        Task(Other, AssignedTaskStatus.Todo, due: Thursday.AddDays(-5));
        Task(null, AssignedTaskStatus.Todo, due: Thursday.AddDays(-5));
        _db.SaveChanges();

        var t = (await MyDay().BuildAsync(thursday9)).Tasks;
        Assert.Equal((1, 1, 3, 1, 1), (t.DoneToday, t.InReview, t.Open, t.DueTomorrow, t.Overdue));
    }

    [Fact]
    public async Task Ramadan_flag_in_my_day_follows_the_settings()
    {
        var s = WorkdaySettings.Defaults();
        s.RamadanStart = new DateOnly(2026, 12, 1);
        s.RamadanEnd = new DateOnly(2026, 12, 30);
        _db.WorkdaySettings.Add(s);
        _db.SaveChanges();
        Assert.True((await MyDay().BuildAsync(Sunday)).IsRamadan);
    }

    // ─────────── أدوات ───────────

    private sealed class FakeCurrentUser(DataContext db, int id) : ICurrentUserService
    {
        public int UserId => id;
        public bool IsAuthenticated => true;
        public Task<User> GetUserAsync() => db.Users.SingleAsync(u => u.Id == id);
    }

    private UserService Users() => new(_db, new HttpContextAccessor { HttpContext = new DefaultHttpContext() }, new NoLiveSessions());

    private sealed class NoLiveSessions : ILiveSessions
    {
        public void CloseUser(int userId) { }
        public void CloseToken(string tokenHash) { }
    }
}
