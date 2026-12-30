namespace Application.DTOs.Response.EngineeringSupervision
{
    public sealed record SupervisionWarningReasonCountDto(int Reason, string ReasonName, int Count);
}
