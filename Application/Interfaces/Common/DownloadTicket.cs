namespace Application.Interfaces.Common
{
    public sealed record DownloadTicket(int UserId, string SessionHash, string Purpose, int ResourceId, string? Extra);
}
