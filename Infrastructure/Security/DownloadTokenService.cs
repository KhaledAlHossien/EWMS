using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Application.Common;
using Application.Interfaces;
using Infrastructure.Persistence.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Security
{
    /// <summary>
    /// روابط التنزيل قصيرة العمر (<see cref="IDownloadTokenService"/>): الرمز = AES-GCM لمحتواه (المستخدم، بصمة جلسته، الغرض، السجل، الانتهاء)
    /// بمفتاح عشوائي في ذاكرة العملية — لا يُقرأ ولا يُزوَّر من خارج الخادم، وإعادة تشغيل الخادم تبطل الروابط القائمة (عمرها دقيقتان أصلاً).
    /// خادم واحد فقط، مثل ILiveSessions. يُسجَّل Singleton؛ الفحص يقرأ القاعدة بنطاق مستقل.
    /// </summary>
    public sealed class DownloadTokenService : IDownloadTokenService
    {
        private const int NonceSize = 12;
        private const int TagSize = 16;
        private readonly byte[] _key = RandomNumberGenerator.GetBytes(32);
        private readonly IHttpContextAccessor _http;
        private readonly IServiceScopeFactory _scopes;
        private readonly TimeProvider _clock;

        public DownloadTokenService(IHttpContextAccessor http, IServiceScopeFactory scopes, TimeProvider? clock = null)
        {
            _http = http;
            _scopes = scopes;
            _clock = clock ?? TimeProvider.System;
        }

        public TimeSpan Lifetime { get; } = TimeSpan.FromMinutes(2);

        public DownloadToken Issue(string purpose, int resourceId, string? extra = null)
        {
            var user = _http.HttpContext?.User;
            var session = user?.FindFirst(TokenHash.ClaimType)?.Value;
            if (!int.TryParse(user?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId) || string.IsNullOrEmpty(session))
                throw new UnauthorizedAccessException("المستخدم غير مصادق");

            var expires = _clock.GetUtcNow().UtcDateTime.Add(Lifetime);
            var payload = JsonSerializer.SerializeToUtf8Bytes(new Payload(userId, session, purpose, resourceId, extra, expires.Ticks));
            var token = new byte[NonceSize + TagSize + payload.Length];
            var nonce = token.AsSpan(0, NonceSize);
            RandomNumberGenerator.Fill(nonce);
            using (var aes = new AesGcm(_key, TagSize))
                aes.Encrypt(nonce, payload, token.AsSpan(NonceSize + TagSize), token.AsSpan(NonceSize, TagSize));
            return new DownloadToken(Base64Url.EncodeToString(token), expires);
        }

        public async Task<DownloadTicket?> ValidateAsync(string token, CancellationToken ct = default)
        {
            var payload = Open(token);
            if (payload == null || payload.ExpiresTicks < _clock.GetUtcNow().UtcDateTime.Ticks) return null;

            // الجلسة التي طلبت الرابط ما زالت قائمة، وصاحبها فعّال (تعطيل الحساب يبطل جلساته أصلاً)
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<DataContext>();
            var now = DateTime.UtcNow;
            var live = await db.UserTokens.AnyAsync(t => t.TokenHash == payload.Session && t.UserId == payload.UserId
                                                         && !t.IsRevoked && t.ExpiresAt > now, ct)
                       && await db.Users.AnyAsync(u => u.Id == payload.UserId && u.IsActive, ct);
            return live ? new DownloadTicket(payload.UserId, payload.Session, payload.Purpose, payload.ResourceId, payload.Extra) : null;
        }

        private Payload? Open(string? token)
        {
            if (string.IsNullOrWhiteSpace(token) || token.Length > 2048) return null;
            byte[] data;
            try { data = Base64Url.DecodeFromChars(token); }
            catch (FormatException) { return null; }
            if (data.Length <= NonceSize + TagSize) return null;

            var plain = new byte[data.Length - NonceSize - TagSize];
            try
            {
                using var aes = new AesGcm(_key, TagSize);
                aes.Decrypt(data.AsSpan(0, NonceSize), data.AsSpan(NonceSize + TagSize), data.AsSpan(NonceSize, TagSize), plain);
                return JsonSerializer.Deserialize<Payload>(plain);
            }
            catch (Exception ex) when (ex is CryptographicException or JsonException) { return null; }
        }

        private sealed record Payload(int UserId, string Session, string Purpose, int ResourceId, string? Extra, long ExpiresTicks);
    }
}
