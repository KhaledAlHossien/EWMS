using Application.DTOs.Request.SystemSettings;
using Application.DTOs.Response.SystemSettings;
using Domain.Entities.SystemSettings;
using Domain.Enums.SystemSettings;

namespace Application.Features.SystemSettings.WelcomeMessages
{
    /// <summary>الدوال المشتركة بين عمليات الرسائل الترحيبية وتسجيل الدخول ومكتبة اليوم</summary>
    public static class WelcomeMessageSupport
    {
        /// <summary>يُكتب في نص الرسالة أو عنوانها فيُستبدل باسم المستخدم</summary>
        public const string NameToken = "{الاسم}";
        public const string DefaultTitle = "أهلاً بك";
        public const string NotFound = "الرسالة الترحيبية غير موجودة";
        public const string SystemMessageDelete = "رسالة من مكتبة النظام: عطّلها بدل حذفها";

        public static WelcomeMessageResponseDto ToDto(WelcomeMessage m) => new()
        {
            Id = m.Id,
            Title = m.Title,
            Message = m.Message,
            IsActive = m.IsActive,
            Period = m.Period,
            PeriodName = PeriodAr(m.Period),
            Category = m.Category,
            CategoryName = CategoryAr(m.Category),
            DaysOfWeek = m.DaysOfWeek,
            Source = m.Source,
            Season = m.Season,
            SeasonName = SeasonAr(m.Season),
            IsSystem = m.IsSystem,
            CreatedAt = m.CreatedAt,
            UpdatedAt = m.UpdatedAt
        };

        /// <summary>
        /// ينسخ حقول النموذج إلى الرسالة. isNew: ما لم يُرسَل يأخذ الافتراضي (Login، ترحيب، كل الأيام، أي موسم)؛
        /// في التعديل يبقى على حاله (واجهة قديمة لا ترسل الحقول الجديدة لا تمحو تصنيف رسالة من المكتبة).
        /// </summary>
        public static void Apply(WelcomeMessage m, WelcomeMessageRequestDto dto, bool isNew)
        {
            m.Title = dto.Title?.Trim() ?? string.Empty;
            m.Message = dto.Message.Trim();
            m.IsActive = dto.IsActive;
            m.Period = dto.Period ?? (isNew ? WorkdayPeriod.Login : m.Period);
            m.Category = dto.Category ?? (isNew ? WelcomeMessageCategory.Greeting : m.Category);
            m.DaysOfWeek = dto.DaysOfWeek ?? (isNew ? 0 : m.DaysOfWeek);
            m.Season = dto.Season ?? (isNew ? MessageSeason.Any : m.Season);
            if (dto.Source != null || isNew)
                m.Source = string.IsNullOrWhiteSpace(dto.Source) ? null : dto.Source.Trim();
        }

        private static string Fill(string text, string fullName) => text.Replace(NameToken, fullName.Trim());

        private static string TitleOf(WelcomeMessage m) => string.IsNullOrWhiteSpace(m.Title) ? DefaultTitle : m.Title;

        /// <summary>الرسالة كما يراها المستخدم عند الدخول: العنوان الفارغ = «أهلاً بك»، و«{الاسم}» = اسمه</summary>
        public static LoginWelcomeDto ForLogin(WelcomeMessage m, string fullName) => new()
        {
            Title = Fill(TitleOf(m), fullName),
            Message = Fill(m.Message, fullName)
        };

        /// <summary>رسالة مكتبة اليوم بالقاعدة نفسها (العنوان الافتراضي واستبدال الاسم)</summary>
        public static TodayWelcomeMessageDto ForToday(WelcomeMessage m, string fullName) => new()
        {
            Id = m.Id,
            Period = m.Period,
            Category = m.Category,
            Title = Fill(TitleOf(m), fullName),
            Message = Fill(m.Message, fullName),
            Source = m.Source
        };

        public static string PeriodAr(WorkdayPeriod p) => p switch
        {
            WorkdayPeriod.Login => "عند تسجيل الدخول",
            WorkdayPeriod.BeforeWork => "قبل بداية الدوام",
            WorkdayPeriod.WorkStart => "بداية الدوام",
            WorkdayPeriod.Morning => "الصباح",
            WorkdayPeriod.Midday => "منتصف الدوام",
            WorkdayPeriod.BeforeEnd => "قبيل نهاية الدوام",
            WorkdayPeriod.WorkEnd => "نهاية الدوام",
            WorkdayPeriod.AfterWork => "بعد الدوام",
            WorkdayPeriod.Friday => "يوم الجمعة",
            WorkdayPeriod.Holiday => "العطلة الرسمية",
            _ => string.Empty
        };

        public static string CategoryAr(WelcomeMessageCategory c) => c switch
        {
            WelcomeMessageCategory.Greeting => "ترحيب",
            WelcomeMessageCategory.Dhikr => "ذكر ودعاء",
            WelcomeMessageCategory.Hadith => "حديث وآية",
            WelcomeMessageCategory.WorkTip => "نصيحة عمل",
            WelcomeMessageCategory.Motivation => "تحفيز",
            WelcomeMessageCategory.Health => "تذكير صحي",
            WelcomeMessageCategory.Farewell => "ختام الدوام",
            _ => string.Empty
        };

        public static string SeasonAr(MessageSeason s) => s switch
        {
            MessageSeason.Ramadan => "رمضان فقط",
            MessageSeason.NotRamadan => "خارج رمضان",
            _ => "كل الأيام"
        };
    }
}
