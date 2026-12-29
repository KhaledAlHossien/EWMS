using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Bids;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.SaveChecklist
{
    /// <summary>إجابات البطاقة كلها، والعقد قيد الإعداد</summary>
    public class SaveSupervisionContractChecklistCommandHandler : IRequestHandler<SaveSupervisionContractChecklistCommand, SupervisionContractChecklistResultDto>
    {
        private readonly ISupervisionContractService _service;
        private readonly ISupervisionChecklistService _checklists;
        private readonly SupervisionContractSupport _support;
        private readonly SupervisionContractChecklistSupport _checklist;
        private readonly SupervisionKit _kit;

        public SaveSupervisionContractChecklistCommandHandler(ISupervisionContractService service, ISupervisionChecklistService checklists, SupervisionContractSupport support,
            SupervisionContractChecklistSupport checklist, SupervisionKit kit)
        {
            _service = service;
            _checklists = checklists;
            _support = support;
            _checklist = checklist;
            _kit = kit;
        }

        public async Task<SupervisionContractChecklistResultDto> Handle(SaveSupervisionContractChecklistCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _support.LoadOpenAsync(request.Id, viewer);
            SupervisionContractSupport.EnsureEditable(contract);
            await _checklists.LoadAnswersAsync(contract);
            SupervisionBidSupport.ApplyAnswers(contract.Answers, request.Dto.Answers, await _checklists.GetActiveItemIdsAsync(SupervisionChecklist.ContractSigning));
            contract.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(contract, request.Dto.RowVersion);

            var result = await _checklist.DetailAsync(contract, viewer);
            await _kit.LogAsync(contract.Project, SupervisionEntityType.Contract, contract.Id, SupervisionLogAction.Edited,
                $"حدّث بطاقة التحقق قبل توقيع العقد {SupervisionContractSupport.Label(contract)}",
                result.Missing == 0 ? "البنود كلها متوفرة" : $"غير متوفر أو لم يُفحص: {result.Missing} من {result.Items.Count}");
            return result;
        }
    }
}
