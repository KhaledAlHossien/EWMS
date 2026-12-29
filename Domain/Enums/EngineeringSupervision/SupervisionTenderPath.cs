namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>مسار التعاقد كما يقرره آمر الصرف (دليل قسم التعاقد)</summary>
    public enum SupervisionTenderPath
    {
        Direct = 1,       // شراء مباشر أو تراضٍ: طلب عروض أسعار ثم فتحها
        Public = 2,       // مناقصة عامة أو عروض أسعار بمغلفين: وثائق ثم مالي، والأرخص المطابق يفوز
        MultiStage = 3    // متعدد المراحل بثلاثة مغلفات: وثائق ثم فني ثم مالي، والفوز بنتيجة موزونة
    }
}
