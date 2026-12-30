namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>إنشاء العقد من الترسية: بياناته كلها من كتابها ومن الطلب، وهنا ما ليس فيهما</summary>
    public class SupervisionTenderContractFormDto
    {
        /// <summary>لعقد بالدولار وحده، واختياري: كم ليرة للدولار (يُكتب أو يُعدَّل بعده أيضاً)</summary>
        public decimal? UsdToSypRate { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
