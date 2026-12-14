namespace Domain.Enums.SystemSettings
{
    /// <summary>موسم الرسالة: كل الأيام، أو أيام رمضان فقط، أو خارج رمضان فقط</summary>
    public enum MessageSeason
    {
        Any = 0,
        Ramadan = 1,
        NotRamadan = 2
    }
}
