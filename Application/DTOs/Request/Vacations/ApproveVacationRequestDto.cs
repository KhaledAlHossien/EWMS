namespace Application.DTOs.Request.Vacations
{
    public class ApproveVacationRequestDto
    {
        public bool Approve { get; set; }
        public string? Reason { get; set; }  // سبب الرفض
    }
}
