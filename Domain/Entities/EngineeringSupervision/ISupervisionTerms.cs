namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// الشروط المالية والمدد: في إعدادات الفرع قيمها الافتراضية، وفي كل عقد نسخته الخاصة منها (تُنسخ عند إنشائه،
    /// فلا يغيّره تعديل الإعدادات لاحقاً). النسب مئوية (1 = ‎1%).
    /// </summary>
    public interface ISupervisionTerms
    {
        /// <summary>الغرامة عن كل يوم تأخير %</summary>
        decimal DailyPenaltyPercent { get; set; }
        /// <summary>تتضاعف كل كم يوماً (null = لا تتضاعف)</summary>
        int? PenaltyDoublesEveryDays { get; set; }
        /// <summary>سقف الغرامة %</summary>
        decimal PenaltyCapPercent { get; set; }
        /// <summary>أقصى تأخير قبل سحب المشروع (null = بلا حد)</summary>
        int? MaxDelayDays { get; set; }
        /// <summary>التأمين النهائي %</summary>
        decimal FinalGuaranteePercent { get; set; }
        /// <summary>المحتجز من كل كشف حتى الاستلام النهائي %</summary>
        decimal RetentionPercent { get; set; }
        /// <summary>حد أوامر التغيير زيادةً أو نقصاناً %</summary>
        decimal ChangeLimitPercent { get; set; }
        int WarrantyMonths { get; set; }
    }
}
