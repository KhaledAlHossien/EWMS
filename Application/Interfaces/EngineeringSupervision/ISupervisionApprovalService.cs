using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>قراءة التواقيع الإلكترونية (تُكتب مع وثيقتها في ISupervisionDocumentService)</summary>
    public interface ISupervisionApprovalService
    {
        /// <summary>وثيقة هذا التوقيع؛ null = لا وجود له (أُعيد إرسال الوثيقة أو سُحبت)</summary>
        Task<int?> GetDocumentIdAsync(int approvalId);
        /// <summary>تواقيع وثيقة، بلا أسماء ولا أعلام</summary>
        Task<List<SupervisionSignatureDto>> GetForDocumentAsync(int documentId);
        /// <summary>صور التواقيع على وثيقة كما كانت وقت القرار، بأرقام سطورها (للطباعة)</summary>
        Task<Dictionary<int, string>> GetImagesAsync(int documentId);
        /// <summary>التواقيع التي جاء دورها ويستطيعها المستخدم، الأقدم انتظاراً أولاً</summary>
        /// <param name="asMember">يوقّع محاضر اللجان التي هو عضو فيها</param>
        /// <param name="roles">المناصب التي يوقّع بها</param>
        Task<(List<SupervisionPendingApprovalDto> Items, int Total)> GetPendingAsync(int viewerId, bool asMember,
            IReadOnlyCollection<SupervisionSignerRole> roles, int? branchLimit, int page, int pageSize);
    }
}
