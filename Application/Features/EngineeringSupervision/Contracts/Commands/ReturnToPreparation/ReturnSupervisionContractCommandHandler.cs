using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.ReturnToPreparation
{
    /// <summary>
    /// تصحيح خطأ إدخال في عقد موقّع أو مصدَّق قبل المباشرة: يُفتح للتعديل، ويُمسح تاريخا التوقيع والتصديق ليُسجَّلا من جديد
    /// (وهما محفوظان في سجل النشاط مع السبب).
    /// </summary>
    public class ReturnSupervisionContractCommandHandler : IRequestHandler<ReturnSupervisionContractCommand, SupervisionContractDto>
    {
        private readonly SupervisionContractSupport _support;
        private readonly SupervisionKit _kit;

        public ReturnSupervisionContractCommandHandler(SupervisionContractSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractDto> Handle(ReturnSupervisionContractCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _support.LoadOpenAsync(request.Id, viewer);
            if (!SupervisionRules.CanReturnToPreparation(contract.Status))
                throw new InvalidOperationException($"العقد {SupervisionRules.Name(contract.Status)} — يُعاد إلى الإعداد العقد الموقّع قبل المباشرة فقط");
            var details = $"السبب: {request.Dto.Reason.Trim()}\nكان: {SupervisionRules.Name(contract.Status)}، التوقيع {contract.ContractDate:yyyy/MM/dd}"
                + (contract.CertifiedDate is DateTime certified ? $"، التصديق {certified:yyyy/MM/dd}" : string.Empty);

            contract.Status = SupervisionContractStatus.Preparing;
            contract.ContractDate = null;
            contract.CertifiedDate = null;
            SupervisionTenderRules.FollowContract(contract, DateTime.Now);
            return await _support.SaveActionAsync(contract, request.Dto.RowVersion, viewer, SupervisionLogAction.StatusChanged,
                $"أعاد العقد {SupervisionContractSupport.Label(contract)} إلى الإعداد", details);
        }
    }
}
