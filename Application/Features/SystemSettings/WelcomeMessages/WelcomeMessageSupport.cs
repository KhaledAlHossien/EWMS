using Application.DTOs.Response;
using Domain.Entities;

namespace Application.Features.SystemSettings.WelcomeMessages
{
    /// <summary>الدوال المشتركة بين عمليات الرسائل الترحيبية وتسجيل الدخول</summary>
    public static class WelcomeMessageSupport
    {
        /// <summary>يُكتب في نص الرسالة أو عنوانها فيُستبدل باسم المستخدم عند الدخول</summary>
        public const string NameToken = "{الاسم}";
        public const string DefaultTitle = "أهلاً بك";
        public const string NotFound = "الرسالة الترحيبية غير موجودة";

        public static WelcomeMessageResponseDto ToDto(WelcomeMessage m) => new()
        {
            Id = m.Id,
            Title = m.Title,
            Message = m.Message,
            IsActive = m.IsActive,
            CreatedAt = m.CreatedAt,
            UpdatedAt = m.UpdatedAt
        };

        /// <summary>الرسالة كما يراها المستخدم عند الدخول: العنوان الفارغ = «أهلاً بك»، و«{الاسم}» = اسمه</summary>
        public static LoginWelcomeDto ForLogin(WelcomeMessage m, string fullName)
        {
            var name = fullName.Trim();
            string Fill(string text) => text.Replace(NameToken, name);
            return new()
            {
                Title = Fill(string.IsNullOrWhiteSpace(m.Title) ? DefaultTitle : m.Title),
                Message = Fill(m.Message)
            };
        }
    }
}
