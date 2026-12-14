using System.Security.Claims;
using System.Text.Encodings.Web;
using Application.Common;
using Application.Interfaces.Common;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace API.Downloads
{
    /// <summary>
    /// مخطط مصادقة لروابط التنزيل قصيرة العمر (IDownloadTokenService): يقرأ ?token= فقط في نقاط النهاية التي تطلبه صراحةً
    /// ([Authorize(AuthenticationSchemes = DownloadTokenAuthentication.SchemeName, Policy = …)])، فلا يفتح الرمز أي نقطة أخرى.
    /// الهوية = صاحب الرمز (NameIdentifier + بصمة جلسته)، فتعمل السياسات وCurrentUserService كما مع JWT.
    /// </summary>
    public sealed class DownloadTokenAuthentication : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "DownloadToken";
        private const string QueryKey = "token";

        private readonly IDownloadTokenService _tokens;

        public DownloadTokenAuthentication(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
            IDownloadTokenService tokens) : base(options, logger, encoder) => _tokens = tokens;

        /// <summary>محتوى رمز الطلب الحالي بعد التحقق منه (null خارج هذا المخطط)</summary>
        public static DownloadTicket? TicketOf(HttpContext context) => context.Items[typeof(DownloadTicket)] as DownloadTicket;

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var token = Request.Query[QueryKey].ToString();
            if (string.IsNullOrEmpty(token)) return AuthenticateResult.NoResult();

            var ticket = await _tokens.ValidateAsync(token, Context.RequestAborted);
            if (ticket == null) return AuthenticateResult.Fail("Invalid download token");

            Context.Items[typeof(DownloadTicket)] = ticket;
            var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, ticket.UserId.ToString()),
                new Claim(TokenHash.ClaimType, ticket.SessionHash)
            ], SchemeName);
            return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
        }

        /// <summary>رابط منتهٍ أو غير صالح: رسالة عربية (يفتحه المتصفح مباشرة، لا واجهة تعرضها)</summary>
        protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
            WriteAsync(StatusCodes.Status401Unauthorized, "رابط التنزيل منتهي الصلاحية أو غير صالح — عد إلى الصفحة واضغط زر التنزيل من جديد");

        protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
            WriteAsync(StatusCodes.Status403Forbidden, "لا تملك صلاحية تنزيل هذا الملف");

        private Task WriteAsync(int status, string message)
        {
            Response.StatusCode = status;
            Response.Headers.CacheControl = "no-store";
            return Response.WriteAsJsonAsync(new { statusCode = status, message });
        }
    }
}
