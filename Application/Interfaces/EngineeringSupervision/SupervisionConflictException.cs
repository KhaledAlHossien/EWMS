namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>
    /// غيّر مستخدم آخر السجل نفسه في اللحظة نفسها فلم يُحفظ شيء. رسالة للمستخدم (400) كغيرها، والمعالج الذي يستطيع إعادة عمله على
    /// النسخة الجديدة (توقيعان متزامنان) يلتقطها ويعيده.
    /// </summary>
    public class SupervisionConflictException : InvalidOperationException
    {
        public SupervisionConflictException(string message) : base(message) { }
    }
}
