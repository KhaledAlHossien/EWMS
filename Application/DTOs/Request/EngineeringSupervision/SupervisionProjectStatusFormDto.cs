namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionProjectStatusFormDto
    {
        /// <summary>1 جارٍ، 2 معلّق، 3 مكتمل، 4 ملغى</summary>
        public int Status { get; set; }
        /// <summary>إلزامي للتعليق والإلغاء وإعادة فتح مشروع مكتمل أو ملغى</summary>
        public string? Reason { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
