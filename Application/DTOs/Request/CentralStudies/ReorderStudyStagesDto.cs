namespace Application.DTOs.Request.CentralStudies
{
    public class ReorderStudyStagesDto
    {
        /// <summary>كل مراحل المشروع بالترتيب الجديد</summary>
        public List<int> StageIds { get; set; } = [];
    }
}
