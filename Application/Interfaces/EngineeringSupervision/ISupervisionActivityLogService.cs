using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>سجل النشاط (إلحاقي)</summary>
    public interface ISupervisionActivityLogService
    {
        Task AddAsync(SupervisionActivityLog log);
        /// <summary>كل ما حدث في المشروع وعقوده وكفالاته ومرفقاته (الأحدث أولاً)</summary>
        Task<(List<SupervisionActivityLogDto> Items, int Total)> GetForProjectAsync(int projectId, int page, int pageSize);
        /// <summary>سجل مقاول (بلا مشروع)</summary>
        Task<(List<SupervisionActivityLogDto> Items, int Total)> GetForEntityAsync(SupervisionEntityType type, int entityId, int page, int pageSize);
        /// <summary>سجل وثيقة وحدها، ومعه رفع مرفقاتها الباقية عليها</summary>
        Task<(List<SupervisionActivityLogDto> Items, int Total)> GetForDocumentAsync(int documentId, int page, int pageSize);
        /// <summary>آخر حدث من نوعه على سجل: تفاصيله ووقته (سبب آخر تغيير لحالة المشروع)</summary>
        Task<(string? Details, DateTime CreatedAt)?> GetLastAsync(SupervisionEntityType type, int entityId, SupervisionLogAction action);
    }
}
