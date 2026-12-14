namespace Application.DTOs.Response.SystemSettings
{
    /// <summary>
    /// زاوية الفجر، وزاوية العشاء أو مدته بعد المغرب. رابطة العالم الإسلامي: 18° / 17°.
    /// جامعة أم القرى: 18.5° / العشاء بعد المغرب بـ 90 دقيقة (120 في رمضان).
    /// </summary>
    public class PrayerMethodParamsDto
    {
        public double FajrAngle { get; set; }
        public double? IshaAngle { get; set; }
        public int? IshaMinutesAfterMaghrib { get; set; }
        public int? IshaMinutesAfterMaghribInRamadan { get; set; }
    }
}
