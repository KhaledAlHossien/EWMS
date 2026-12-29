namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>كم معاملة تنتظر عند خطوة، وكم منها متأخر</summary>
    public sealed record SupervisionWaitingStepDto(int Step, string StepName, int Count, int Late);
}
