namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>صلاحيات نوع من الوثائق</summary>
    public sealed record SupervisionDocumentPermissions(string View, string Create, string Edit, string Delete);
}
