namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>إعلان فشل عملية تعاقد أو إلغاؤها: السبب نصاً، وتصنيفه للمؤشرات</summary>
    public class SupervisionTenderCloseDto : SupervisionReasonDto
    {
        /// <summary>SupervisionTenderClosingCause؛ فارغ = يستنتجه النظام من عدد العروض، وإلا «سبب آخر»</summary>
        public int? Cause { get; set; }
    }
}
