namespace Application.DTOs.Request.AssignedTasks
{
    public class ClaimAssignedTaskRequestDto
    {
        /// <summary>true = أتولّى المهمة، false = أتخلّى عنها</summary>
        public bool Claim { get; set; } = true;
    }
}
