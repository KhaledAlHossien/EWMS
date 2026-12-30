using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <param name="CurrentValue">قيمته الآن بعد أوامر التغيير المعتمدة</param>
    /// <param name="AwardedAt">تاريخ كتاب ترسية عمليته؛ فارغ لعقد أُضيف مباشرة</param>
    /// <param name="Estimate">الكلفة التقديرية لعمليته بعملة العقد؛ فارغة إن اختلفت العملتان أو لا صلاحية</param>
    /// <param name="Secret">السعر السري لعمليته؛ كذلك</param>
    public sealed record SupervisionContractIndicatorRow(int ContractorId, SupervisionContractStatus Status, DateTime StatusSince, SupervisionCurrency Currency, decimal Value, decimal CurrentValue,
        DateTime? ContractDate, DateTime? CertifiedDate, DateTime? CommencementDate, DateTime? RequestedAt, DateTime? AwardedAt, decimal? Estimate, decimal? Secret);
}
