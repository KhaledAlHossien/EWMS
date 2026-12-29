using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Update
{
    /// <summary>عقد قيد الإعداد فقط، ببنوده كلها (ما غاب عن القائمة يُحذف)</summary>
    public class UpdateSupervisionContractCommandHandler : IRequestHandler<UpdateSupervisionContractCommand, SupervisionContractDto>
    {
        private readonly ISupervisionContractService _service;
        private readonly SupervisionContractSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionContractCommandHandler(ISupervisionContractService service, SupervisionContractSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractDto> Handle(UpdateSupervisionContractCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var dto = request.Dto;
            var contract = await _support.LoadOpenAsync(request.Id, viewer, withItems: true);
            SupervisionContractSupport.EnsureEditable(contract);
            var before = await _support.DetailAsync(contract.Id, viewer);

            // المقاول المحفوظ يبقى ولو أُوقف بعد إضافته (ينبَّه عليه)، والتوقيع هو ما يُمنع
            if (dto.ContractorId != contract.ContractorId)
            {
                if (contract.Tender is { } tender)
                    throw new InvalidOperationException($"العقد من ترسية العملية {tender.Number} — لا يُغيَّر مقاوله. سجّل انسحاب الفائز أو ألغِ العقد لتُرسى على غيره");
                contract.ContractorId = await _support.EligibleContractorAsync(dto.ContractorId);
            }
            if (dto.Terms != null) SupervisionRules.CopyTerms(dto.Terms, contract);
            await _support.ApplyAsync(dto, contract);
            contract.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(contract, dto.RowVersion);

            var after = await _support.DetailAsync(contract.Id, viewer);
            var changes = SupervisionContractChanges.Between(before, after);
            if (changes.Any)
                await _kit.LogAsync(contract.Project, SupervisionEntityType.Contract, contract.Id, SupervisionLogAction.Edited,
                    $"عدّل العقد {SupervisionContractSupport.Label(contract)}", changes.Text);
            return after;
        }
    }
}
