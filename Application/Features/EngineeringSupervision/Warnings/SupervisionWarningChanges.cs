using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;

namespace Application.Features.EngineeringSupervision.Warnings
{
    /// <summary>ما تغيّر في إنذار لسجل النشاط</summary>
    public static class SupervisionWarningChanges
    {
        public static SupervisionChanges Between(SupervisionWarningDto before, SupervisionWarningDto after) =>
            SupervisionDocumentChanges.Between(before.Document, after.Document)
                .Add("المخالفة", before.ReasonName, after.ReasonName)
                .AddLong("المطلوب من المقاول", before.RequiredAction, after.RequiredAction)
                .Add("المهلة حتى", before.Deadline, after.Deadline);
    }
}
