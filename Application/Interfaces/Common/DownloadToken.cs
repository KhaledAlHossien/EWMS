namespace Application.Interfaces.Common
{
    public sealed record DownloadToken(string Value, DateTime ExpiresAt);
}
