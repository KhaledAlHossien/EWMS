namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionChecklistAnswerFormDto
    {
        public int ItemId { get; set; }
        public bool IsAvailable { get; set; }
        public string? Note { get; set; }
    }
}
