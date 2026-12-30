using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>أوامر التغيير وملاحقها (رؤوسها في ISupervisionDocumentService)</summary>
    public interface ISupervisionChangeService
    {
        /// <summary>بأرقام وثائقها، بلا رؤوس ولا بنود؛ ومع كل أمر ملحقه</summary>
        Task<Dictionary<int, SupervisionContractChangeDto>> GetDtosAsync(IReadOnlyCollection<int> ids);

        /// <summary>آخر ترتيب بين أوامر العقد المعتمدة (0 = لا أمر)</summary>
        Task<int> GetLastSequenceAsync(int contractId);

        Task<bool> HasJustificationAsync(int documentId);

        /// <summary>كتاب غرامة العقد (ومعه مطابقة كشوفه إن طُلبت) بانتظار التواقيع أو مؤرشفاً: حُسب على قيمة العقد وبنوده قبل الأمر</summary>
        Task<SupervisionDependantRow?> GetSettlementAsync(int contractId, bool withPriceMatch);

        /// <summary>أرقام أوامر العقد التي لم تُعتمد بعد (مسودة أو بانتظار التواقيع أو مرفوضة)</summary>
        Task<List<string>> GetUndecidedAsync(int contractId);

        /// <summary>مجموع التمديد في أوامر العقد المعتمدة التي سرت حتى يوم بعينه</summary>
        /// <param name="exceptId">أمر يُطبع: مدة العقد قبله</param>
        Task<int> GetExtensionAsync(int contractId, DateTime until, int exceptId);

        /// <summary>أرقام أوامر العقد المعتمدة التي تغيّر قيمته أو مدته ولم يُؤرشف ملحقها</summary>
        Task<List<string>> GetWithoutAnnexAsync(int contractId);
    }
}
