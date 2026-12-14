namespace Application.DTOs.Response.Dashboard
{
    public class StudyStageCountsDto
    {
        public int AwaitingAssignment { get; set; }
        public int Assigned { get; set; }
        public int StartOrdered { get; set; }
        public int Responded { get; set; }
        public int Cancelled { get; set; }
        public int Delivered { get; set; }
    }
}
