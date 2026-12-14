namespace Application.DTOs.Response.CentralStudies
{
    public class StudySchedulePredecessorDto
    {
        public int Uid { get; set; }
        /// <summary>0 FF، 1 FS، 2 SF، 3 SS (كما في MSPDI)</summary>
        public int Type { get; set; }
        public string TypeName { get; set; } = string.Empty;
        public decimal LagDays { get; set; }
    }
}
