using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>سجلات المرفقات (المحتوى في مجلد المرفقات — IFileStore)</summary>
    public interface ISupervisionAttachmentService
    {
        Task<List<SupervisionAttachmentDto>> GetForOwnerAsync(SupervisionEntityType ownerType, int ownerId);
        /// <summary>صور ملاحظة من كل الزيارات</summary>
        Task<List<SupervisionAttachmentDto>> GetForFindingAsync(int findingId);
        Task<SupervisionAttachmentDto?> GetDtoAsync(int id);
        Task<SupervisionAttachment?> GetByIdAsync(int id);
        Task<int> CountForOwnerAsync(SupervisionEntityType ownerType, int ownerId);
        /// <summary>الصور الموقّعة لوثيقة</summary>
        Task<int> CountScansAsync(int documentId);
        Task AddAsync(SupervisionAttachment attachment);
        Task UpdateAsync(SupervisionAttachment attachment);
        Task DeleteAsync(SupervisionAttachment attachment);
    }
}
