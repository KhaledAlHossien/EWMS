using Application.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Contracts
{
    /// <summary>بطاقة التحقق قبل توقيع العقد: تذكير لا يمنع التوقيع</summary>
    public class SupervisionContractChecklistSupport
    {
        private readonly ISupervisionChecklistService _service;

        public SupervisionContractChecklistSupport(ISupervisionChecklistService service) => _service = service;

        public async Task<SupervisionContractChecklistResultDto> DetailAsync(SupervisionContract contract, Viewer viewer)
        {
            var items = await _service.GetForContractAsync(contract.Id);
            return new SupervisionContractChecklistResultDto
            {
                ContractId = contract.Id,
                Items = items,
                Missing = items.Count(i => i.IsAvailable != true),
                RowVersion = contract.RowVersion,
                CanEdit = SupervisionRules.IsEditable(contract.Status) && SupervisionRules.IsOpen(contract.Project.Status)
                    && SupervisionRules.Can(viewer, SupervisionPermissions.EditContract, contract.Project.BranchId)
            };
        }
    }
}
